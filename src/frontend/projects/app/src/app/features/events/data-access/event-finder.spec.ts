import { HttpBackend } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';

import { noConditions, SearchConditions } from '../domain/event-search';
import { newEventValues } from '../domain/event-values';
import { DAY, TimeRange } from '../domain/time';
import { EventCalendar } from './event-calendar';
import { EventFinder } from './event-finder';
import { Events } from './events';
import { SampleApi } from './testing/sample-api';
import { SampleState } from './testing/sample-state';

const now = new Date(2027, 5, 15, 12).getTime();

describe('EventFinder', () => {
  let finder: EventFinder;
  let api: SampleApi;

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
      providers: [Events, EventCalendar, EventFinder, SampleApi, { provide: HttpBackend, useExisting: SampleApi }],
    });
    finder = TestBed.inject(EventFinder);
    api = TestBed.inject(SampleApi);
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

  describe('marks on the timeline', () => {
    const year = (value: number): TimeRange => ({
      from: new Date(value, 5, 1).getTime(),
      to: new Date(value, 6, 1).getTime(),
    });
    const found = () => finder.foundIds() ?? new Set();

    beforeEach(() => settle(finder.show(year(2027))));

    it('are everything found in the shown years, not only the loaded page', async () => {
      const own = TestBed.inject(SampleState)
        .events()
        .filter(({ participates, startsAt }) => participates && new Date(startsAt).getFullYear() === 2027);

      await search({ involvement: 'member', order: 'oldest' });
      expect(ids()).not.toContain('rafting');
      expect(own.every(({ id }) => found().has(id))).toBe(true);

      const { size } = found();
      await settle(finder.show(year(2025)));
      expect(found().size).toBeGreaterThan(size);
    });

    it('do not ask for a loaded year again', async () => {
      await search({ text: 'сплав' });
      const { length } = api.requests;

      await settle(finder.show(year(2027)));

      expect(api.requests).toHaveLength(length);
    });

    it('take the dates into account', async () => {
      await search({ from: '2027-06-16', to: '2027-06-16' });

      expect(found()).toContain('forest-camp');
      expect(found()).not.toContain('rafting');
    });

    it('disappear together with the conditions', async () => {
      await search({ text: 'сплав' });
      expect(found()).toContain('rafting');

      await search();

      expect(finder.foundIds()).toBeNull();
    });

    it('follow a change of an event, as the open list does', async () => {
      await settle(finder.watchList(true));
      await search({ text: 'сплав' });

      TestBed.inject(SampleState).changeEvent('rafting', { name: 'Байдарки' });
      await settle(finder.refresh());

      expect(ids()).not.toContain('rafting');
      expect(found()).not.toContain('rafting');
    });
  });

  it('reads a closed list again only when it opens', async () => {
    await search();
    TestBed.inject(SampleState).events.set([]);

    await settle(finder.refresh());
    expect(ids()).not.toEqual([]);

    await settle(finder.watchList(true));
    expect(ids()).toEqual([]);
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
