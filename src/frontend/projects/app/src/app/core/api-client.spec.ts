import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { EventsService, getEventsResource } from '../api';
import { type GetEventsParams } from '../api/model';

const page = (number: number) => ({ items: [], page: number, pageSize: 20, totalCount: 0 });

// What the application relies on in the generated client: the options of the generator can change it
describe('API client', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    document.cookie = 'XSRF-TOKEN=; max-age=0';
    http.verify();
  });

  it('sends the CSRF token with a request that changes state', () => {
    document.cookie = 'XSRF-TOKEN=token';

    TestBed.inject(EventsService).publishEvent('event-1').subscribe();

    const { request } = http.expectOne({ method: 'POST', url: '/api/events/event-1/publish' });
    expect(request.headers.get('X-XSRF-TOKEN')).toBe('token');
  });

  it('reads a list again when its parameters change', async () => {
    const params = signal<GetEventsParams>({ search: 'поход', page: 1 });
    const events = TestBed.runInInjectionContext(() => getEventsResource(params));
    TestBed.tick();
    http.expectOne((request) => request.params.get('page') === '1').flush(page(1));
    await TestBed.inject(ApplicationRef).whenStable();
    expect(events.value()?.page).toBe(1);

    params.set({ search: 'поход', page: 2 });
    TestBed.tick();

    const { request } = http.expectOne((request) => request.params.get('page') === '2');
    expect(request.url).toBe('/api/events');
    expect(request.params.get('search')).toBe('поход');
  });
});
