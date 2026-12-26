import { HttpBackend } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';

import { noConditions, SearchConditions } from '../domain/event-search';
import { newEventValues } from '../domain/event-values';
import { DAY } from '../domain/time';
import { EventCalendar } from './event-calendar';
import { EventFinder } from './event-finder';
import { Events } from './events';
import { SampleApi } from './sample-api';
import { SampleState } from './sample-state';

const now = new Date(2027, 5, 15, 12).getTime();

describe('EventFinder', () => {
  let finder: EventFinder;

  const settle = async <T>(action: Promise<T>): Promise<T> => {
    await vi.runAllTimersAsync();
    return action;
  };
  const search = (changes: Partial<SearchConditions> = {}) => settle(finder.search({ ...noConditions, ...changes }));
  const loaded = () => finder.events.loaded()?.items ?? [];
  const ids = () => loaded().map(({ id }) => id);

  beforeEach(() => {
    vi.useFakeTimers({ now });
    TestBed.configureTestingModule({
      providers: [Events, EventCalendar, SampleApi, { provide: HttpBackend, useExisting: SampleApi }],
    });
    finder = TestBed.inject(EventFinder);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('gives every event without drafts, the newest first, and nothing is marked as found', async () => {
    expect(finder.events.loaded()).toBeNull();

    await search();

    const starts = loaded().map(({ startsAt }) => startsAt);
    expect(starts).toEqual([...starts].sort((a, b) => b - a));
    expect(finder.events.loaded()?.total).toBe(
      TestBed.inject(SampleState)
        .events()
        .filter(({ status }) => status !== 'draft').length,
    );
    expect(finder.foundIds()).toBeNull();
  });

  it('finds a part of the name in any case', async () => {
    await search({ text: ' СПЛАВ ' });

    expect(ids()).toContain('rafting');
    expect(loaded().every(({ name }) => name === 'Большой сплав')).toBe(true);
  });

  it('marks everything found, not only the loaded page', async () => {
    await search({ involvement: 'member' });

    const total = finder.events.loaded()?.total ?? 0;
    expect(total).toBeGreaterThan(loaded().length);
    expect(finder.foundIds()?.size).toBe(total);
  });

  it('shows drafts among the own events and pending applications separately', async () => {
    await search({ involvement: 'member', from: '2027-06-01' });
    expect(ids()).toContain('spring-camp');
    expect(ids()).not.toContain('topography');

    await search({ involvement: 'applied' });
    expect(ids()).toEqual(['first-aid']);
  });

  it('finds the events that go on in the period, not only start in it', async () => {
    // From 14 till 17 June
    await search({ from: '2027-06-16', to: '2027-06-16' });
    expect(ids()).toContain('forest-camp');

    await search({ from: '2027-06-18', to: '2027-06-18' });
    expect(ids()).not.toContain('forest-camp');
  });

  it('puts a new event first in the order of creation', async () => {
    const values = newEventValues({ from: now + DAY, to: now + 2 * DAY });
    const created = await settle(TestBed.inject(Events).create({ ...values, name: 'Новый поход' }));

    await search({ involvement: 'member', order: 'created-last' });
    expect(created).toEqual({ status: 'saved', id: ids()[0] });
    expect(loaded()[0]?.memberCount).toBe(1);
  });

  it('forgets the answer for conditions that have changed meanwhile', async () => {
    void finder.search({ ...noConditions, text: 'сплав' });

    await search({ involvement: 'applied' });

    expect(ids()).toEqual(['first-aid']);
  });
});
