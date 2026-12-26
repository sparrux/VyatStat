import { HttpBackend, HttpErrorResponse, HttpEvent, HttpRequest, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { asapScheduler, delay, Observable, of, switchMap, throwError } from 'rxjs';

import { EventDetails as ApiEventDetails, EventSummary } from '../../../api/model';
import { SampleEvent } from './sample-events';
import { SampleState } from './sample-state';

/** The server of the tests: answers the readings of the events from the sample data. */
@Injectable()
export class SampleApi extends HttpBackend {
  private readonly state = inject(SampleState);

  readonly requests: string[] = [];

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

  private answer({ method, url, params }: HttpRequest<unknown>): HttpResponse<unknown> | HttpErrorResponse {
    if (method === 'GET' && url === '/api/events') {
      return new HttpResponse({ body: this.list((name) => params.get(name)) });
    }
    const id = /^\/api\/events\/([^/]+)$/.exec(url)?.[1];
    if (method !== 'GET' || id === undefined) {
      throw new Error(`Unexpected request ${method} ${url}`);
    }
    const event = this.state.events().find((item) => item.id === id);
    if (!event) {
      return new HttpErrorResponse({ status: 404, error: { status: 404, code: 'Events.Event.NotFound' } });
    }
    return new HttpResponse({ body: detailsOf(event) });
  }

  private list(param: (name: string) => string | null) {
    const [from, to] = [param('from'), param('to')];
    const [page, pageSize] = [Number(param('page') ?? 1), Number(param('pageSize') ?? 20)];
    const direction = param('sortOrder') === 'asc' ? 1 : -1;
    const found = this.state
      .events()
      .filter(
        ({ status, participates, startsAt, endsAt }) =>
          (param('involvement') === 'member' ? participates : status !== 'draft') &&
          (from === null || endsAt > Date.parse(from)) &&
          (to === null || startsAt < Date.parse(to)),
      )
      .sort((a, b) => direction * (a.startsAt - b.startsAt));
    return {
      items: found.slice((page - 1) * pageSize, page * pageSize).map(summaryOf),
      ...{ page, pageSize, totalCount: found.length },
    };
  }
}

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
      id: `own-${id}`,
      status: own.status,
      createdAt,
      resolvedAt: own.status === 'pending' ? null : createdAt,
      rejectionReason: own.status === 'rejected' ? own.reason : null,
    },
  };
};
