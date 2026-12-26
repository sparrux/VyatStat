import { inject, Injectable, signal } from '@angular/core';
import { Observable } from 'rxjs';

import { EventsService } from '../../../api';
import { MemberSummary } from '../../../api/model';
import { Session } from '../../../core/auth/session';
import { Connection } from '../../../core/connection/connection';
import { menuItems } from '../domain/event-actions';
import { EventDetails } from '../domain/event-details';
import { canAssignRoles, FoundUser, Member } from '../domain/members';
import { Decision, PendingRegistration, ResolvedRegistration } from '../domain/registrations';
import { RoleValues } from '../domain/role-values';
import { EventRole } from '../domain/roles';
import { candidateOf, memberOf, pendingOf, resolvedOf, roleOf, roleRequestOf } from './event-mapping';
import { Events } from './events';
import { PagedList, PageRequest } from './paged-list';

/** The largest page that the API gives. */
const ALL_ROLES_PAGE = 100;

/**
 * The members of the selected event, its roles and the applications for it. They follow the event: after an action it is
 * read again, and then its people are, as far as the user may see them. An action ends when everything is read, also
 * after a refusal; the refusal is thrown.
 */
@Injectable()
export class EventMembers {
  private readonly api = inject(EventsService);
  private readonly connection = inject(Connection);
  private readonly session = inject(Session);
  private readonly events = inject(Events);

  private event: EventDetails | null = null;
  private shown: Promise<void> = Promise.resolve();
  private readonly allRoles = signal<readonly EventRole[]>([]);

  /** Empty until they are loaded, and for those who do not need them. */
  readonly roles = this.allRoles.asReadonly();
  readonly members = new PagedList<Member>();
  readonly pending = new PagedList<PendingRegistration>();
  readonly history = new PagedList<ResolvedRegistration>();
  /** Everyone who may be added, by the alphabet. */
  readonly users = new PagedList<FoundUser>();

  /** Ends when the people of the event are loaded. They are loaded again only when the event has been read again. */
  show(event: EventDetails | null): Promise<void> {
    if (event !== this.event) {
      if (event?.id !== this.event?.id) {
        [this.members, this.pending, this.history, this.users].forEach((list) => {
          list.clear();
        });
        this.allRoles.set([]);
      }
      this.event = event;
      this.shown = event ? this.load(event) : Promise.resolve();
    }
    return this.shown;
  }

  /** Until the answer comes, the users of the previous search stay. */
  async search(text: string): Promise<void> {
    const { event } = this;
    const search = text.trim();
    if (event) {
      await this.users.start((page) =>
        this.read(() => this.api.getCandidates(event.id, { ...(search && { search }), ...page }), candidateOf),
      );
    }
  }

  async add(eventId: string, userId: string): Promise<void> {
    try {
      await this.act(eventId, this.api.addMember(eventId, { userId }));
    } finally {
      // The user is marked there now
      if (this.event?.id === eventId) {
        await this.users.reload();
      }
    }
  }

  assignRoles(eventId: string, memberId: string, roleIds: readonly string[]): Promise<void> {
    return this.act(eventId, this.api.assignRoles(eventId, memberId, { roleIds: [...roleIds] }));
  }

  remove(eventId: string, memberId: string): Promise<void> {
    return this.act(eventId, this.api.removeMember(eventId, memberId));
  }

  decide(eventId: string, registrationId: string, decision: Decision): Promise<void> {
    return this.act(
      eventId,
      decision === 'approve'
        ? this.api.approveRegistration(eventId, registrationId)
        : this.api.rejectRegistration(eventId, registrationId),
    );
  }

  /** Changes a role or, without it, creates one. */
  saveRole(eventId: string, role: EventRole | null, values: RoleValues): Promise<void> {
    const request = roleRequestOf(role, values);
    return this.act(
      eventId,
      role ? this.api.updateRole(eventId, role.id, request) : this.api.createRole(eventId, request),
    );
  }

  /** The members who had no other role become participants. */
  removeRole(eventId: string, roleId: string): Promise<void> {
    return this.act(eventId, this.api.deleteRole(eventId, roleId));
  }

  private async act(eventId: string, request: Observable<unknown>): Promise<void> {
    try {
      await this.events.act(eventId, request);
    } finally {
      await this.show(this.events.selected() ?? null);
    }
  }

  /** Asks only for what the user may see: the server refuses the rest. */
  private async load(event: EventDetails): Promise<void> {
    const { id } = event;
    const menu = menuItems(event);
    const loading = [
      refresh(this.members, (page) => {
        const ownId = this.session.user()?.id;
        return this.read(
          () => this.api.getMembers(id, page),
          (member: MemberSummary) => memberOf(member, ownId),
        );
      }),
    ];
    if (menu.includes('requests')) {
      loading.push(
        refresh(this.pending, (page) =>
          this.read(() => this.api.getRegistrations(id, { isResolved: false, ...page }), pendingOf),
        ),
        refresh(this.history, (page) =>
          this.read(() => this.api.getRegistrations(id, { isResolved: true, ...page }), resolvedOf),
        ),
      );
    } else {
      this.pending.clear();
      this.history.clear();
    }
    if (menu.includes('roles') || canAssignRoles(event)) {
      loading.push(this.loadRoles(event));
    } else {
      this.allRoles.set([]);
    }
    await Promise.all(loading);
  }

  /** All of them at once: the names are compared with every role. */
  private async loadRoles(event: EventDetails): Promise<void> {
    const roles: EventRole[] = [];
    for (let page = 1, total = 1; (page - 1) * ALL_ROLES_PAGE < total; page++) {
      const answer = await this.read(() => this.api.getRoles(event.id, { page, pageSize: ALL_ROLES_PAGE }), roleOf);
      // The event may have been read again meanwhile
      if (!answer || this.event !== event) {
        return;
      }
      roles.push(...answer.items);
      total = answer.total;
    }
    this.allRoles.set(roles);
  }

  private async read<T, R>(
    request: () => Observable<{ readonly items: readonly T[]; readonly totalCount: number }>,
    toItem: (item: T) => R,
  ): Promise<{ items: R[]; total: number } | undefined> {
    const answer = await this.connection.read(request);
    return answer && { items: answer.items.map(toItem), total: answer.totalCount };
  }
}

/** A list that is already there keeps its length. */
function refresh<T extends { readonly id: string }>(
  list: PagedList<T>,
  read: (page: PageRequest) => Promise<{ items: T[]; total: number } | undefined>,
): Promise<void> {
  return list.loaded() ? list.reload() : list.start(read);
}
