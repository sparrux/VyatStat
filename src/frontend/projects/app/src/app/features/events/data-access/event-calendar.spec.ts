import { HttpBackend } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';

import { DAY, TimeRange } from '../domain/time';
import { EventCalendar } from './event-calendar';
import { SampleApi } from './sample-api';
import { SampleState } from './sample-state';

const now = new Date(2027, 5, 15, 12).getTime();
const around = (time: number, days: number): TimeRange => ({ from: time - days * DAY, to: time + days * DAY });

describe('EventCalendar', () => {
  let calendar: EventCalendar;
  let api: SampleApi;

  const show = async (range: TimeRange) => {
    const shown = calendar.show(range);
    await vi.runAllTimersAsync();
    await shown;
  };
  const ids = () => calendar.events().map(({ id }) => id);

  beforeEach(() => {
    vi.useFakeTimers({ now });
    TestBed.configureTestingModule({
      providers: [EventCalendar, SampleApi, { provide: HttpBackend, useExisting: SampleApi }],
    });
    calendar = TestBed.inject(EventCalendar);
    api = TestBed.inject(SampleApi);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('is loading until the shown range is known', async () => {
    const shown = calendar.show(around(now, 10));
    expect(calendar.loading()).toBe(true);

    await vi.runAllTimersAsync();
    await shown;

    expect(calendar.loading()).toBe(false);
    expect(ids()).toContain('forest-camp');
  });

  it('does not ask for a loaded year again', async () => {
    await show(around(now, 10));

    const { length } = api.requests;

    await show(around(now, 20));

    expect(api.requests).toHaveLength(length);
  });

  it('has every event once when the range covers several years', async () => {
    await show(around(now, 800));

    // The years that go one after another are asked for together
    expect(api.requests.filter((url) => url.includes('&page=1'))).toHaveLength(1);
    expect(new Set(ids()).size).toBe(ids().length);
  });

  it('loads every page of a long list', async () => {
    const [sample] = TestBed.inject(SampleState).events();
    TestBed.inject(SampleState).events.set(
      Array.from({ length: 230 }, (_, index) => ({ ...sample, id: `event-${String(index)}` })),
    );

    await show(around(now, 10));

    expect(calendar.events()).toHaveLength(230);
  });

  it('does not show drafts', async () => {
    await show(around(now, 30));

    expect(ids()).not.toContain('spring-camp');
  });

  it('names the neighbours of an empty range', async () => {
    await show(around(now + 900 * DAY, 5));
    expect(calendar.neighbours()).toEqual({ previous: expect.anything() as unknown, next: null });

    await show(around(now, 10));
    expect(calendar.neighbours()).toBeNull();
  });

  it('names the neighbours when the shown range changes while its year is loading', async () => {
    void calendar.show(around(now + 900 * DAY, 5));

    await show(around(now + 901 * DAY, 5));

    expect(calendar.neighbours()?.previous).not.toBeNull();
  });

  it('forgets the answer for a range that is not shown any more', async () => {
    void calendar.show(around(now + 900 * DAY, 5));

    await show(around(now, 10));

    expect(calendar.neighbours()).toBeNull();
  });

  it('has the neighbours when the last event of the shown range is gone', async () => {
    await show(around(now, 3));
    const { events } = TestBed.inject(SampleState);
    const gone = calendar.events().filter(({ startsAt, endsAt }) => endsAt > now - 3 * DAY && startsAt < now + 3 * DAY);
    events.update((all) => all.filter(({ id }) => !gone.some((event) => event.id === id)));

    gone.forEach(({ id }) => {
      calendar.replace(id, null);
    });
    await vi.runAllTimersAsync();

    expect(gone).not.toEqual([]);
    expect(calendar.neighbours()?.next).not.toBeNull();
  });

  it('offers the current event of the user first', async () => {
    expect((await calendar.findNearest(now))?.id).toBe('forest-camp');
    expect((await calendar.findNearest(now + 4 * DAY))?.id).toBe('winter-hike');
  });

  it('does not offer a draft or a cancelled event', async () => {
    const { events } = TestBed.inject(SampleState);
    events.update((all) =>
      all
        .filter(({ id }) => ['spring-camp', 'ice-climbing'].includes(id))
        .map((event) => ({ ...event, participates: true })),
    );

    expect(await calendar.findNearest(now)).toBeNull();
  });
});
