import { computed, inject, Injectable, signal } from '@angular/core';

import { compareMembers, FoundUser } from '../domain/members';
import { RoleValues } from '../domain/role-values';
import { EventRole } from '../domain/roles';
import { SampleList } from './sample-list';
import { EventPeople, participantRoles, sampleUsers } from './sample-people';
import { SampleState } from './sample-state';

const byNickname = new Intl.Collator('ru').compare;

/**
 * The members of the selected event, its roles and the applications for it. Sample data until the pages are connected
 * to the API (#68).
 */
@Injectable({ providedIn: 'root' })
export class EventMembers {
  private readonly state = inject(SampleState);
  private readonly answer = () => this.state.answer();

  private readonly eventId = signal<string | null>(null);
  /** Becomes `eventId` when its people are loaded. */
  private requested: string | null = null;
  private readonly people = computed(() => this.state.people().get(this.eventId() ?? ''));
  /** The text of the last search that has got its answer. */
  private readonly found = signal<string | null>(null);
  private searched = '';

  readonly roles = computed(() => this.people()?.roles ?? []);
  readonly members = this.list(({ members }) => [...members].sort(compareMembers));
  readonly pending = this.list(({ pending }) => pending);
  readonly history = this.list(({ history }) => history);

  /** Everyone who may be added, by the alphabet. */
  readonly users = new SampleList<FoundUser>(
    computed(() => {
      const [people, text] = [this.people(), this.found()];
      if (!people || text === null) {
        return null;
      }
      const members = new Set(people.members.map(({ nickname }) => nickname));
      return sampleUsers
        .filter((nickname) => nickname.toLowerCase().includes(text))
        .sort(byNickname)
        .map((nickname) => ({ id: nickname, nickname, participates: members.has(nickname) }));
    }),
    this.answer,
  );

  /** Shows the people of another event. */
  async open(eventId: string | null): Promise<void> {
    this.requested = eventId;
    this.eventId.set(null);
    [this.members, this.pending, this.history].forEach((list) => {
      list.reset();
    });
    await this.answer();
    if (eventId !== null && this.requested === eventId) {
      this.state.changePeople(eventId);
      this.eventId.set(eventId);
    }
  }

  /** Until the answer comes, the users of the previous search stay. */
  async search(text: string): Promise<void> {
    this.searched = text;
    await this.answer();
    if (this.searched === text) {
      this.users.reset();
      this.found.set(text.trim().toLowerCase());
    }
  }

  async add(eventId: string, userId: string): Promise<void> {
    await this.answer();
    this.state.admit(eventId, userId);
  }

  async assignRoles(eventId: string, memberId: string, roleIds: readonly string[]): Promise<void> {
    await this.answer();
    this.state.changePeople(eventId, ({ roles, members }) => {
      const assigned = roles.filter(({ id }) => roleIds.includes(id));
      return { members: members.map((member) => (member.id === memberId ? { ...member, roles: assigned } : member)) };
    });
    this.state.updateAccess(eventId);
  }

  /** Changes a role or, without its id, creates one. */
  async saveRole(eventId: string, roleId: string | null, { name, permissions }: RoleValues): Promise<void> {
    await this.answer();
    this.changeRoles(eventId, (roles) =>
      roleId === null
        ? [...roles, { id: crypto.randomUUID(), name, kind: 'custom', permissions }]
        : roles.map((role) => (role.id === roleId ? { ...role, name, permissions } : role)),
    );
  }

  /** The members who had no other role become participants. */
  async removeRole(eventId: string, roleId: string): Promise<void> {
    await this.answer();
    this.changeRoles(eventId, (roles) => roles.filter(({ id }) => id !== roleId));
  }

  async remove(eventId: string, memberId: string): Promise<void> {
    await this.answer();
    this.state.changePeople(eventId, ({ members }) => ({ members: members.filter(({ id }) => id !== memberId) }));
  }

  async approve(eventId: string, registrationId: string): Promise<void> {
    await this.answer();
    const application = this.state
      .people()
      .get(eventId)
      ?.pending.find(({ id }) => id === registrationId);
    if (application) {
      this.state.admit(eventId, application.nickname);
    }
  }

  async reject(eventId: string, registrationId: string): Promise<void> {
    await this.answer();
    this.state.reject(eventId, 'byOrganizer', registrationId);
  }

  private changeRoles(eventId: string, change: (roles: readonly EventRole[]) => readonly EventRole[]): void {
    this.state.changePeople(eventId, ({ roles, members }) => {
      const changed = change(roles);
      return {
        roles: changed,
        members: members.map((member) => {
          const own = member.roles.flatMap(({ id }) => changed.find((role) => role.id === id) ?? []);
          return { ...member, roles: own.length > 0 ? own : participantRoles(changed) };
        }),
      };
    });
    this.state.updateAccess(eventId);
  }

  private list<T>(items: (people: EventPeople) => readonly T[]): SampleList<T> {
    return new SampleList(
      computed(() => {
        const people = this.people();
        return people ? items(people) : null;
      }),
      this.answer,
    );
  }
}
