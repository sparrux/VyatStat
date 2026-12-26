import { computed, inject, Injectable, signal } from '@angular/core';

import { EventItem, Neighbours } from '../domain/event-item';
import { TimeRange } from '../domain/time';
import { EventListReader, momentOf } from './event-list-reader';
import { itemOf } from './event-mapping';
import { EventYears } from './event-years';

const isIn =
  ({ from, to }: TimeRange) =>
  (event: EventItem) =>
    event.endsAt > from && event.startsAt < to;

/** The events of the timeline. Drafts are not in the common list of the API. */
@Injectable()
export class EventCalendar {
  private readonly reader = inject(EventListReader);
  private readonly years = new EventYears(this.reader);

  private readonly range = signal<TimeRange | null>(null);
  private readonly emptyRange = signal<Neighbours | null>(null);

  readonly events = this.years.events;

  /** A part of the shown range is not loaded yet. */
  readonly loading = computed(() => {
    const range = this.range();
    return !!range && !this.years.cover(range);
  });

  /** Known only when the shown range is loaded and there is nothing in it. */
  readonly neighbours = this.emptyRange.asReadonly();

  /** Loads what is missing in the range that the user sees. */
  async show(range: TimeRange): Promise<void> {
    this.range.set(range);
    await this.years.load(range);

    if (this.range() !== range || this.loading()) {
      return;
    }
    if (this.events().some(isIn(range))) {
      this.emptyRange.set(null);
      return;
    }
    const neighbours = await this.findNeighbours(range);
    if (neighbours && this.range() === range) {
      this.emptyRange.set(neighbours);
    }
  }

  /** Reads the shown years again; the others are read again when the user returns to them. */
  async refresh(): Promise<void> {
    this.years.expire();
    const range = this.range();
    if (range) {
      await this.show(range);
    }
  }

  /** Shows the event as it is after an action of the user; `null` when it is not available any more. */
  replace(id: string, event: EventItem | null): void {
    this.years.replace(id, event?.status === 'draft' ? null : event);
    // The range may have become empty, or its neighbours may be others now
    const range = this.range();
    if (range) {
      void this.show(range);
    }
  }

  /** The event that goes on now or starts next among those of the user; `null` when there is none. */
  async findNearest(now: number): Promise<EventItem | null> {
    // The list has the drafts and the cancelled events of the user too
    const answer = await this.reader.read({
      ...{ involvement: 'member', from: momentOf(now) },
      ...{ sortBy: 'startsAt', sortOrder: 'asc', pageSize: 100 },
    });
    return answer?.items.map(itemOf).find(({ status }) => status !== 'draft' && status !== 'cancelled') ?? null;
  }

  /** There is nothing in the range, so what starts before it has ended before it too. */
  private async findNeighbours({ from, to }: TimeRange): Promise<Neighbours | null> {
    const [previous, next] = await Promise.all([
      this.reader.read({ to: momentOf(from), sortBy: 'startsAt', sortOrder: 'desc', pageSize: 1 }),
      this.reader.read({ from: momentOf(to), sortBy: 'startsAt', sortOrder: 'asc', pageSize: 1 }),
    ]);
    return previous && next
      ? { previous: previous.items.map(itemOf)[0] ?? null, next: next.items.map(itemOf)[0] ?? null }
      : null;
  }
}
