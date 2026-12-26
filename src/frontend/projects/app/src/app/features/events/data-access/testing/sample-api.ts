import { HttpBackend, HttpErrorResponse, HttpEvent, HttpRequest, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { asapScheduler, delay, Observable, of, switchMap, throwError } from 'rxjs';

import {
  AddMemberRequest,
  AssignRolesRequest,
  ErrorResponse,
  EventDetails as ApiEventDetails,
  EventRequest,
  EventSummary,
  RegistrationSummary,
  RoleRequest,
} from '../../../../api/model';
import { Member } from '../../domain/members';
import { PendingRegistration, ResolvedRegistration } from '../../domain/registrations';
import { builtInRoles, EventRole, MemberRole, RoleKind } from '../../domain/roles';
import { toMoment } from '../../domain/zoned-time';
import { accessOf, SampleEvent, USER } from './sample-events';
import { createSamplePeople, EventPeople, participantRoles, SampleMember, sampleUsers } from './sample-people';
import { SampleState } from './sample-state';

/** The server of the tests: reads and changes the events of the sample data and their people. */
@Injectable()
export class SampleApi extends HttpBackend {
  private readonly state = inject(SampleState);

  readonly requests: string[] = [];
  /** The errors for the next requests that are not readings: a refusal with this body or, with `null`, no answer. */
  readonly refusals: (Partial<ErrorResponse> | null)[] = [];

  handle(request: HttpRequest<unknown>): Observable<HttpEvent<unknown>> {
    this.requests.push(request.urlWithParams);
    return of(request).pipe(
      delay(0, asapScheduler),
      switchMap(() => {
        const answer = this.answer(request);
        return answer instanceof HttpErrorResponse ? throwError(() => answer) : of(answer);
      }),
    );
  }

  private answer({ method, url, params, body }: HttpRequest<unknown>): HttpResponse<unknown> | HttpErrorResponse {
    if (method === 'GET' && url === '/api/events') {
      return new HttpResponse({ body: this.list((name) => params.get(name)) });
    }
    if (method === 'GET' && url === '/api/auth/antiforgery') {
      return new HttpResponse({ status: 204 });
    }
    const refusal = method === 'GET' ? undefined : this.refusals.shift();
    if (refusal !== undefined) {
      return new HttpErrorResponse({ status: refusal?.status, error: refusal });
    }
    if (method === 'POST' && url === '/api/events') {
      const id = crypto.randomUUID();
      this.create(id, body as EventRequest);
      return new HttpResponse({ status: 201, body: { id } });
    }
    const [, id, action = ''] = /^\/api\/events\/([^/]+)(?:\/(.+))?$/.exec(url) ?? [];
    const event = this.state.events().find((item) => item.id === id);
    if (!event) {
      return new HttpErrorResponse({ status: 404, error: { status: 404, code: 'Events.Event.NotFound' } });
    }
    if (method === 'GET' && !action) {
      return new HttpResponse({ body: detailsOf(event) });
    }
    if (method === 'GET') {
      const found = this.people(event, action, (name) => params.get(name));
      return found
        ? new HttpResponse({ body: pageOf(found, (name) => params.get(name)) })
        : new HttpErrorResponse({ status: 403, error: { status: 403, code: 'Events.Event.Forbidden' } });
    }
    if (this.changePeople(id, `${method} ${action}`, body)) {
      return new HttpResponse({ status: 204 });
    }
    this.change(event, `${method} ${action}`.trim(), body as EventRequest);
    return new HttpResponse({ status: 204 });
  }

  private create(id: string, request: EventRequest): void {
    const draft: SampleEvent = {
      ...infoOf(request),
      ...{ id, createdAt: Date.now(), status: 'draft', participates: true, registrationIsOpen: false },
      ...{ creator: USER, access: accessOf.creator, ownRegistration: null },
    };
    this.state.events.update((events) => [...events, draft]);
  }

  private change(event: SampleEvent, action: string, request: EventRequest): void {
    const { id } = event;
    switch (action) {
      case 'PUT':
        this.state.changeEvent(id, infoOf(request));
        break;
      case 'DELETE':
        this.state.events.update((events) => events.filter((item) => item.id !== id));
        break;
      case 'POST publish':
        this.state.changeEvent(id, { status: 'published' });
        break;
      case 'POST cancel':
        this.state.changeEvent(id, { status: 'cancelled', registrationIsOpen: false });
        this.state.reject(id, 'eventCancelled');
        break;
      case 'POST registration/open':
        this.state.changeEvent(id, { registrationIsOpen: true });
        break;
      case 'POST registration/close':
        this.state.changeEvent(id, { registrationIsOpen: false });
        break;
      case 'POST registrations':
        if (event.registrationPolicy === 'auto') {
          this.state.changeEvent(id, { participates: true, ownRegistration: { id: 'own', status: 'approved' } });
          this.state.admitSelf(id);
        } else {
          this.state.changeEvent(id, { ownRegistration: { id: 'own', status: 'pending' } });
        }
        break;
      case 'POST registrations/own/cancel':
        this.state.changeEvent(id, { ownRegistration: { id: 'own', status: 'cancelled' } });
        break;
      case 'POST leave':
        this.state.changeEvent(id, { participates: false, access: accessOf.guest });
        this.state.removeSelf(id);
        break;
      default:
        throw new Error(`Unexpected request ${action}`);
    }
  }

  /** `null` when the user may not see it. */
  private people({ id, participates, access }: SampleEvent, list: string, param: Param): readonly unknown[] | null {
    this.state.changePeople(id);
    const people = this.state.people().get(id);
    if (!people) {
      throw new Error(`There are no people of ${id}`);
    }
    const { members, roles, pending, history } = people;
    switch (list) {
      case 'members':
        return [...members].sort(compareMembers).map((member) => ({
          ...{ id: member.id, userId: member.nickname, nickname: member.nickname },
          ...{ joinedAt: isoOf(member.joinedAt), roles: member.roles.map(roleOf) },
        }));
      case 'candidates': {
        const text = param('search')?.toLowerCase() ?? '';
        const found = sampleUsers.filter((nickname) => nickname.toLowerCase().includes(text));
        const isMember = (nickname: string) => members.some((member) => member.nickname === nickname);
        return access.canAddActors
          ? found
              .sort(new Intl.Collator('ru').compare)
              .map((nickname) => ({ userId: nickname, nickname, isMember: isMember(nickname) }))
          : null;
      }
      case 'registrations':
        return access.canManageRegistrations
          ? param('isResolved') === 'true'
            ? history.map(resolvedOf)
            : pending.map(pendingOf)
          : null;
      case 'roles':
        return participates ? roles.map((role) => ({ ...roleOf(role), permissions: role.permissions })) : null;
      default:
        throw new Error(`Unexpected list ${list}`);
    }
  }

  /** `false` when the action is not about the people. */
  private changePeople(id: string, action: string, body: unknown): boolean {
    const [, method, list, itemId, rest] =
      /^(\w+) (members|registrations|roles)(?:\/([^/]+))?(?:\/(.+))?$/.exec(action) ?? [];
    this.state.changePeople(id);
    switch ([method, list, itemId && ':id', rest].filter(Boolean).join(' ')) {
      case 'POST members':
        this.state.admit(id, (body as AddMemberRequest).userId);
        break;
      case 'DELETE members :id':
        this.state.changePeople(id, ({ members }) => ({ members: members.filter((member) => member.id !== itemId) }));
        break;
      case 'PUT members :id roles': {
        const { roleIds } = body as AssignRolesRequest;
        this.state.changePeople(id, ({ roles, members }) => {
          const assigned = roles.filter((role) => roleIds.includes(role.id));
          return { members: members.map((member) => (member.id === itemId ? { ...member, roles: assigned } : member)) };
        });
        this.state.updateAccess(id);
        break;
      }
      case 'POST registrations :id approve': {
        const pending = this.state.people().get(id)?.pending ?? [];
        this.state.admit(id, pending.find((item) => item.id === itemId)?.nickname ?? '');
        break;
      }
      case 'POST registrations :id reject':
        this.state.reject(id, 'byOrganizer', itemId);
        break;
      case 'POST roles':
        this.changeRoles(id, (roles) => [
          ...roles,
          { id: crypto.randomUUID(), kind: 'custom', ...(body as RoleRequest) },
        ]);
        break;
      case 'PUT roles :id':
        this.changeRoles(id, (roles) =>
          roles.map((role) => (role.id === itemId ? { ...role, ...(body as RoleRequest) } : role)),
        );
        break;
      case 'DELETE roles :id':
        this.changeRoles(id, (roles) => roles.filter((role) => role.id !== itemId));
        break;
      default:
        return false;
    }
    return true;
  }

  private changeRoles(id: string, change: (roles: readonly EventRole[]) => readonly EventRole[]): void {
    this.state.changePeople(id, ({ roles, members }): Partial<EventPeople> => {
      const changed = change(roles);
      return {
        roles: changed,
        members: members.map((member) => {
          const own = member.roles.flatMap((role) => changed.find((item) => item.id === role.id) ?? []);
          return { ...member, roles: own.length > 0 ? own : participantRoles(changed) };
        }),
      };
    });
    this.state.updateAccess(id);
  }

  private list(param: Param) {
    const [from, to] = [param('from'), param('to')];
    const direction = param('sortOrder') === 'asc' ? 1 : -1;
    const sortBy = param('sortBy') === 'createdAt' ? 'createdAt' : 'startsAt';
    const text = param('search')?.toLowerCase() ?? '';
    const involved = ({ status, participates, ownRegistration }: SampleEvent) =>
      ({ member: participates, applied: ownRegistration?.status === 'pending' })[param('involvement') ?? ''] ??
      status !== 'draft';
    const found = this.state
      .events()
      .filter(
        (event) =>
          involved(event) &&
          event.name.toLowerCase().includes(text) &&
          (from === null || event.endsAt > Date.parse(from)) &&
          (to === null || event.startsAt < Date.parse(to)),
      )
      .sort((a, b) => direction * (a[sortBy] - b[sortBy] || (a.id < b.id ? -1 : 1)));
    const answer = pageOf(found, param);
    return {
      ...answer,
      items: answer.items.map((event) => ({
        ...summaryOf(event),
        memberCount: (this.state.people().get(event.id) ?? createSamplePeople(event, Date.now())).members.length,
      })),
    };
  }
}

type Param = (name: string) => string | null;

function pageOf<T>(all: readonly T[], param: Param) {
  const [page, pageSize] = [Number(param('page') ?? 1), Number(param('pageSize') ?? 20)];
  return { items: all.slice((page - 1) * pageSize, page * pageSize), page, pageSize, totalCount: all.length };
}

const rank: Readonly<Record<RoleKind, number>> = { creator: 0, organizer: 1, custom: 2, participant: 3 };
const highest = ({ roles }: Member) => Math.min(...roles.map(({ kind }) => rank[kind]));
const compareMembers = (a: SampleMember, b: SampleMember) => highest(a) - highest(b) || a.joinedAt - b.joinedAt;

const roleOf = ({ id, name, kind }: MemberRole): MemberRole => ({
  ...{ id, kind },
  name: kind === 'custom' ? name : builtInRoles[kind].serverName,
});

const pendingOf = ({ id, nickname, createdAt }: PendingRegistration): RegistrationSummary => ({
  ...{ id, userId: nickname, nickname, status: 'pending', createdAt: isoOf(createdAt) },
  ...{ resolvedAt: null, rejectionReason: null },
});

const resolvedOf = ({ id, nickname, resolvedAt, outcome }: ResolvedRegistration): RegistrationSummary => ({
  ...{ id, userId: nickname, nickname, status: outcome.status },
  ...{ createdAt: isoOf(resolvedAt), resolvedAt: isoOf(resolvedAt) },
  rejectionReason: outcome.status === 'rejected' ? outcome.reason : null,
});

const infoOf = ({ name, description, schedule, privacy, registrationPolicy }: EventRequest) => ({
  ...{ name, description: description ?? '', timeZone: schedule.timeZoneId, registrationPolicy },
  startsAt: toMoment(schedule.startsAt, schedule.timeZoneId) ?? 0,
  endsAt: toMoment(schedule.endsAt, schedule.timeZoneId) ?? 0,
  isPrivate: privacy === 'private',
});

const isoOf = (time: number) => new Date(time).toISOString();

const summaryOf = (event: SampleEvent): EventSummary => ({
  id: event.id,
  name: event.name,
  schedule: { startsAt: isoOf(event.startsAt), endsAt: isoOf(event.endsAt), timeZoneId: event.timeZone },
  status: event.status,
  privacy: event.isPrivate ? 'private' : 'public',
  registrationStatus: event.registrationIsOpen ? 'open' : 'closed',
  createdAt: isoOf(event.createdAt),
  isMember: event.participates,
  memberCount: 1,
});

const detailsOf = (event: SampleEvent): ApiEventDetails => {
  const { id, name, schedule, status, privacy, registrationStatus, createdAt } = summaryOf(event);
  const own = event.ownRegistration;
  return {
    ...{ id, name, schedule, status, privacy, registrationStatus, createdAt },
    description: event.description,
    registrationPolicy: event.registrationPolicy,
    creatorNickname: event.creator,
    access: { ...event.access, isMember: event.participates },
    ownRegistration: own && {
      id: own.id,
      status: own.status,
      createdAt,
      resolvedAt: own.status === 'pending' ? null : createdAt,
      rejectionReason: own.status === 'rejected' ? own.reason : null,
    },
  };
};
