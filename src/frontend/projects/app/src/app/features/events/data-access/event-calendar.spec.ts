import { TestBed } from '@angular/core/testing';

import { DAY, TimeRange } from '../domain/time';
import { EventCalendar } from './event-calendar';
import { Events } from './events';

const now = new Date(2027, 5, 15, 12).getTime();
const around = (time: number, days: number): TimeRange => ({ from: time - days * DAY, to: time + days * DAY });

describe('EventCalendar', () => {
  let calendar: EventCalendar;

  const show = async (range: TimeRange) => {
    const shown = calendar.show(range);
    await vi.runAllTimersAsync();
    await shown;
  };
  const ids = () => calendar.events().map(({ id }) => id);

  beforeEach(() => {
    vi.useFakeTimers({ now });
    calendar = TestBed.inject(EventCalendar);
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

    void calendar.show(around(now, 20));

    expect(calendar.loading()).toBe(false);
  });

  it('has every event once when the range covers several years', async () => {
    await show(around(now, 800));

    expect(new Set(ids()).size).toBe(ids().length);
  });

  it('does not show drafts, but finds them by the link', async () => {
    await show(around(now, 30));

    expect(ids()).not.toContain('spring-camp');
    expect(TestBed.inject(Events).find('spring-camp')?.status).toBe('draft');
  });

  it('names the neighbours of an empty range', async () => {
    await show(around(now + 900 * DAY, 5));
    expect(calendar.neighbours()).toEqual({ previous: expect.anything() as unknown, next: null });

    await show(around(now, 10));
    expect(calendar.neighbours()).toBeNull();
  });

  it('forgets the answer for a range that is not shown any more', async () => {
    void calendar.show(around(now + 900 * DAY, 5));

    await show(around(now, 10));

    expect(calendar.neighbours()).toBeNull();
  });

  it('offers the current event of the user first', () => {
    expect(calendar.nearest(now)?.id).toBe('forest-camp');
    expect(calendar.nearest(now + 4 * DAY)?.id).toBe('winter-hike');
  });
});
