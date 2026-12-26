import { computed, signal } from '@angular/core';

import { GetEventsParams } from '../../../api/model';
import { EventItem } from '../domain/event-item';
import { TimeRange } from '../domain/time';
import { EventListReader, momentOf } from './event-list-reader';
import { itemOf } from './event-mapping';

/** The largest page that the API gives. */
const PAGE_SIZE = 100;

/**
 * Events loaded by whole calendar years: a loaded year is not asked for again while the user moves around it. The
 * conditions are the same for every year.
 */
export class EventYears {
  /** The years that have been asked for; the promise ends when the year is loaded. */
  private readonly requests = new Map<number, Promise<void>>();
  private readonly years = signal<ReadonlySet<number>>(new Set());
  /** An event may go on in two years, so they are kept by the id. */
  private readonly loaded = signal<ReadonlyMap<string, EventItem>>(new Map());

  /** The number of the last change by `replace`, by the event: an older answer does not undo it. */
  private readonly replaced = new Map<string, number>();
  private changes = 0;

  readonly events = computed<readonly EventItem[]>(() => [...this.loaded().values()]);

  constructor(
    private readonly reader: EventListReader,
    private readonly conditions: Pick<GetEventsParams, 'search' | 'involvement'> = {},
  ) {}

  /** Whether the whole range is loaded. */
  cover(range: TimeRange): boolean {
    return yearsOf(range).every((year) => this.years().has(year));
  }

  /** Loads what is missing in the range that the user sees and a little around it. */
  async load(range: TimeRange): Promise<void> {
    const margin = (range.to - range.from) / 2;
    const around = yearsOf({ from: range.from - margin, to: range.to + margin });
    this.request(around.filter((year) => !this.requests.has(year)));
    await Promise.all(around.map((year) => this.requests.get(year) ?? Promise.resolve()));
  }

  /** What is loaded stays, but the next `load` asks for it again. */
  expire(): void {
    this.requests.clear();
  }

  /** `null` removes the event. */
  replace(id: string, event: EventItem | null): void {
    this.replaced.set(id, ++this.changes);
    this.loaded.update((loaded) => {
      const events = new Map(loaded);
      if (event) {
        events.set(id, event);
      } else {
        events.delete(id);
      }
      return events;
    });
  }

  /** Years that go one after another are one request. */
  private request(years: readonly number[]): void {
    for (let first = 0, next = 1; first < years.length; next++) {
      if (years[next] !== years[next - 1] + 1) {
        const run = years.slice(first, next);
        const request = this.read(run);
        run.forEach((year) => this.requests.set(year, request));
        first = next;
      }
    }
  }

  private async read(years: readonly number[]): Promise<void> {
    const [start, end] = [+new Date(years[0], 0), +new Date(years[years.length - 1] + 1, 0)];
    const [from, to] = [momentOf(start), momentOf(end)];
    const { changes } = this;
    const events: EventItem[] = [];
    for (let page = 1, total = 1; (page - 1) * PAGE_SIZE < total; page++) {
      const answer = await this.reader.read({
        ...this.conditions,
        ...{ from, to, sortBy: 'startsAt', sortOrder: 'asc', page, pageSize: PAGE_SIZE },
      });
      if (!answer) {
        return;
      }
      events.push(...answer.items.map(itemOf));
      total = answer.totalCount;
    }
    const isNewer = ({ id }: EventItem) => (this.replaced.get(id) ?? 0) > changes;
    this.loaded.update((loaded) => {
      // An event of these years that is not in the answer has been deleted, closed or moved
      const rest = [...loaded.values()].filter(
        (event) => isNewer(event) || event.endsAt <= start || event.startsAt >= end,
      );
      const read = events.filter((event) => !isNewer(event));
      return new Map([...rest, ...read].map((event) => [event.id, event]));
    });
    this.years.update((loaded) => new Set([...loaded, ...years]));
  }
}

function yearsOf({ from, to }: TimeRange): number[] {
  const first = new Date(from).getFullYear();
  const last = new Date(to).getFullYear();
  return Array.from({ length: last - first + 1 }, (_, index) => first + index);
}
