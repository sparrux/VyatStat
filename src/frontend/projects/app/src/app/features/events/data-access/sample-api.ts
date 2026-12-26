import { HttpBackend, HttpErrorResponse, HttpEvent, HttpRequest, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { asapScheduler, delay, Observable, of, switchMap, throwError } from 'rxjs';

import { ErrorResponse, EventDetails as ApiEventDetails, EventRequest, EventSummary } from '../../../api/model';
import { toMoment } from '../domain/zoned-time';
import { accessOf, SampleEvent, USER } from './sample-events';
import { createSamplePeople } from './sample-people';
import { SampleState } from './sample-state';

/** The server of the tests: reads and changes the events of the sample data. */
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

  private list(param: (name: string) => string | null) {
    const [from, to] = [param('from'), param('to')];
    const [page, pageSize] = [Number(param('page') ?? 1), Number(param('pageSize') ?? 20)];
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
    return {
      items: found.slice((page - 1) * pageSize, page * pageSize).map((event) => ({
        ...summaryOf(event),
        memberCount: (this.state.people().get(event.id) ?? createSamplePeople(event, Date.now())).members.length,
      })),
      ...{ page, pageSize, totalCount: found.length },
    };
  }
}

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
