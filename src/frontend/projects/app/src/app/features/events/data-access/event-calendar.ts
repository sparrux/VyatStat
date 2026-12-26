import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { EventsService } from '../../../api';
import { GetEventsParams, PagedResultOfEventSummary } from '../../../api/model';
import { refusalOf } from '../../../core/api-errors';
import { Connection } from '../../../core/connection/connection';
import { EventItem, Neighbours } from '../domain/event-item';
import { TimeRange } from '../domain/time';
import { itemOf } from './event-mapping';

/** The largest page that the API gives. */
const PAGE_SIZE = 100;

const isIn =
  ({ from, to }: TimeRange) =>
  (event: EventItem) =>
    event.endsAt > from && event.startsAt < to;

/**
 * The events of the timeline. They are loaded by whole calendar years: a loaded year is not asked for again while the
 * user moves around it. Drafts are not in the common list of the API.
 */
@Injectable()
export class EventCalendar {
  private readonly api = inject(EventsService);
  private readonly connection = inject(Connection);

  /** The years that have been asked for; the promise ends when the year is loaded. */
  private readonly requests = new Map<number, Promise<void>>();
  private readonly years = signal<ReadonlySet<number>>(new Set());
  /** An event may go on in two years, so they are kept by the id. */
  private readonly loaded = signal<ReadonlyMap<string, EventItem>>(new Map());
  private readonly range = signal<TimeRange | null>(null);
  private readonly emptyRange = signal<Neighbours | null>(null);

  readonly events = computed<readonly EventItem[]>(() => [...this.loaded().values()]);

  /** A part of the shown range is not loaded yet. */
  readonly loading = computed(() => {
    const range = this.range();
    return !!range && yearsOf(range).some((year) => !this.years().has(year));
  });

  /** Known only when the shown range is loaded and there is nothing in it. */
  readonly neighbours = this.emptyRange.asReadonly();

  /** Loads what is missing in the range that the user sees and a little around it. */
  async show(range: TimeRange): Promise<void> {
    this.range.set(range);
    const margin = (range.to - range.from) / 2;
    const around = yearsOf({ from: range.from - margin, to: range.to + margin });
    this.request(around.filter((year) => !this.requests.has(year)));
    await Promise.all(around.map((year) => this.requests.get(year) ?? Promise.resolve()));

    if (this.range() !== range || this.loading()) {
      return;
    }
    if (this.events().some(isIn(range))) {
      this.emptyRange.set(null);
      return;
    }
    const neighbours = await ignoreRefusal(this.findNeighbours(range));
    if (neighbours && this.range() === range) {
      this.emptyRange.set(neighbours);
    }
  }

  /** Shows the event as it is after an action of the user; `null` when it is not available any more. */
  replace(id: string, event: EventItem | null): void {
    this.loaded.update((loaded) => {
      const events = new Map(loaded);
      if (event && event.status !== 'draft') {
        events.set(id, event);
      } else {
        events.delete(id);
      }
      return events;
    });
    // The range may have become empty, or its neighbours may be others now
    const range = this.range();
    if (range) {
      void this.show(range);
    }
  }

  /** The event that goes on now or starts next among those of the user; `null` when there is none. */
  async findNearest(now: number): Promise<EventItem | null> {
    // The list has the drafts and the cancelled events of the user too
    const { items } = await this.read({ involvement: 'member', from: momentOf(now), sortOrder: 'asc' });
    return items.map(itemOf).find(({ status }) => status !== 'draft' && status !== 'cancelled') ?? null;
  }

  /** Years that go one after another are one request. */
  private request(years: readonly number[]): void {
    for (let first = 0, next = 1; first < years.length; next++) {
      if (years[next] !== years[next - 1] + 1) {
        const run = years.slice(first, next);
        const request = ignoreRefusal(this.load(run));
        run.forEach((year) => this.requests.set(year, request));
        first = next;
      }
    }
  }

  private async load(years: readonly number[]): Promise<void> {
    const from = momentOf(+new Date(years[0], 0));
    const to = momentOf(+new Date(years[years.length - 1] + 1, 0));
    const events: EventItem[] = [];
    for (let page = 1, total = 1; (page - 1) * PAGE_SIZE < total; page++) {
      const { items, totalCount } = await this.read({ from, to, sortOrder: 'asc', page });
      events.push(...items.map(itemOf));
      total = totalCount;
    }
    this.loaded.update((loaded) => new Map([...loaded, ...events.map((event) => [event.id, event] as const)]));
    this.years.update((loaded) => new Set([...loaded, ...years]));
  }

  /** There is nothing in the range, so what starts before it has ended before it too. */
  private async findNeighbours({ from, to }: TimeRange): Promise<Neighbours> {
    const [previous, next] = await Promise.all([
      this.read({ to: momentOf(from), sortOrder: 'desc', pageSize: 1 }),
      this.read({ from: momentOf(to), sortOrder: 'asc', pageSize: 1 }),
    ]);
    return { previous: previous.items.map(itemOf)[0] ?? null, next: next.items.map(itemOf)[0] ?? null };
  }

  private read(params: GetEventsParams): Promise<PagedResultOfEventSummary> {
    return this.connection.insist(() =>
      firstValueFrom(this.api.getEvents({ sortBy: 'startsAt', pageSize: PAGE_SIZE, ...params })),
    );
  }
}

const momentOf = (time: number) => new Date(time).toISOString();

/** The list is refused only when the session or the nickname is gone, and then the page is already being left. */
async function ignoreRefusal<T>(reading: Promise<T>): Promise<T | undefined> {
  try {
    return await reading;
  } catch (error) {
    // Throws again what is not about a request
    refusalOf(error);
    return undefined;
  }
}

function yearsOf({ from, to }: TimeRange): number[] {
  const first = new Date(from).getFullYear();
  const last = new Date(to).getFullYear();
  return Array.from({ length: last - first + 1 }, (_, index) => first + index);
}
