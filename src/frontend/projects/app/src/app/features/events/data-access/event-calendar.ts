import { computed, Injectable, signal } from '@angular/core';

import { EventItem, Neighbours } from '../domain/event-item';
import { TimeRange } from '../domain/time';
import { createSampleEvents, SampleEvent } from './sample-events';

const answer = () => new Promise<void>((resolve) => setTimeout(resolve, 300));

const isIn =
  ({ from, to }: TimeRange) =>
  (event: EventItem) =>
    event.endsAt > from && event.startsAt < to;

/**
 * The events of the timeline. They are loaded by whole calendar years: a loaded year is not asked for again while the
 * user moves around it. Sample data until the pages are connected to the API (#68).
 */
@Injectable({ providedIn: 'root' })
export class EventCalendar {
  private readonly sample = createSampleEvents(Date.now());

  private readonly requested = new Set<number>();
  private readonly years = signal<ReadonlyMap<number, readonly EventItem[]>>(new Map());
  private readonly range = signal<TimeRange | null>(null);
  private readonly emptyRange = signal<Neighbours | null>(null);

  readonly events = computed<readonly EventItem[]>(() => {
    // An event at the turn of the year is in both of them
    const events = new Map([...this.years().values()].flat().map((event) => [event.id, event]));
    return [...events.values()];
  });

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
    await Promise.all(around.filter((year) => !this.requested.has(year)).map((year) => this.load(year)));

    if (this.range() !== range || this.loading()) {
      return;
    }
    if (this.events().some(isIn(range))) {
      this.emptyRange.set(null);
      return;
    }
    const neighbours = await this.findNeighbours(range);
    if (this.range() === range) {
      this.emptyRange.set(neighbours);
    }
  }

  find(id: string): SampleEvent | undefined {
    return this.sample.find((event) => event.id === id);
  }

  /** The event that goes on now or starts next among those of the user. */
  nearest(now: number): SampleEvent | undefined {
    return this.sample
      .filter(
        ({ status, participates, endsAt }) => participates && isShown(status) && status !== 'cancelled' && endsAt > now,
      )
      .sort((a, b) => a.startsAt - b.startsAt)[0];
  }

  private async load(year: number): Promise<void> {
    this.requested.add(year);
    await answer();
    const range = { from: +new Date(year, 0), to: +new Date(year + 1, 0) };
    const events = this.sample.filter((event) => isShown(event.status) && isIn(range)(event));
    this.years.update((years) => new Map(years).set(year, events));
  }

  private async findNeighbours({ from, to }: TimeRange): Promise<Neighbours> {
    await answer();
    const shown = this.sample.filter(({ status }) => isShown(status)).sort((a, b) => a.startsAt - b.startsAt);
    return {
      previous: shown.filter(({ endsAt }) => endsAt <= from).at(-1) ?? null,
      next: shown.find(({ startsAt }) => startsAt >= to) ?? null,
    };
  }
}

/** Drafts are not in the common list of events. */
const isShown = (status: EventItem['status']) => status !== 'draft';

function yearsOf({ from, to }: TimeRange): number[] {
  const first = new Date(from).getFullYear();
  const last = new Date(to).getFullYear();
  return Array.from({ length: last - first + 1 }, (_, index) => first + index);
}
