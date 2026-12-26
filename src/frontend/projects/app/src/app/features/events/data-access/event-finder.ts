import { computed, inject, Injectable, signal } from '@angular/core';

import { GetEventsParams } from '../../../api/model';
import { EventOrder, FoundEvent, isInPeriod, isNarrowed, periodOf, SearchConditions } from '../domain/event-search';
import { TimeRange } from '../domain/time';
import { EventListReader, momentOf } from './event-list-reader';
import { foundOf } from './event-mapping';
import { EventYears } from './event-years';
import { PagedList } from './paged-list';

/** What is found in the years that the timeline shows. */
interface Marks {
  readonly conditions: SearchConditions;
  readonly years: EventYears;
}

/** The search: its list and the marks of what is found on the timeline. */
@Injectable()
export class EventFinder {
  private readonly reader = inject(EventListReader);

  private conditions: SearchConditions | null = null;
  private range: TimeRange | null = null;
  private listIsOpen = false;
  /** For the last conditions; they become `shownMarks` when they are loaded. */
  private marks: Marks | null = null;
  private readonly shownMarks = signal<Marks | null>(null);

  readonly events = new PagedList<FoundEvent>();

  /** Everything that is found on the timeline, not only in the loaded part of the list; `null` without conditions. */
  readonly foundIds = computed<ReadonlySet<string> | null>(() => {
    const marks = this.shownMarks();
    return (
      marks &&
      new Set(
        marks.years
          .events()
          .filter(isInPeriod(marks.conditions))
          .map(({ id }) => id),
      )
    );
  });

  /** Until the answer comes, the events of the previous search stay. */
  async search(conditions: SearchConditions): Promise<void> {
    this.conditions = conditions;
    const params = paramsOf(conditions);
    await Promise.all([
      this.events.start(async (page) => {
        const answer = await this.reader.read({ ...params, ...page });
        return answer && { items: answer.items.map(foundOf), total: answer.totalCount };
      }),
      this.mark(conditions),
    ]);
  }

  /** The timeline shows another range. */
  async show(range: TimeRange): Promise<void> {
    this.range = range;
    await this.marks?.years.load(range);
  }

  /** A closed list is not read again until it opens. */
  async watchList(isOpen: boolean): Promise<void> {
    this.listIsOpen = isOpen;
    if (isOpen) {
      await this.events.reload();
    }
  }

  /** After a change of an event it may be found or not found any more. */
  async refresh(): Promise<void> {
    if (this.conditions) {
      await Promise.all([this.listIsOpen ? this.events.reload() : undefined, this.mark(this.conditions)]);
    }
  }

  private async mark(conditions: SearchConditions): Promise<void> {
    const marks = isNarrowed(conditions)
      ? { conditions, years: new EventYears(this.reader, filterOf(conditions)) }
      : null;
    this.marks = marks;
    if (this.range) {
      await marks?.years.load(this.range);
    }
    if (this.marks === marks) {
      this.shownMarks.set(marks);
    }
  }
}

/** The dates are not here: for the marks they are compared on the page, as the years are the dates of that request. */
const filterOf = ({ text, involvement }: SearchConditions): Pick<GetEventsParams, 'search' | 'involvement'> => ({
  ...(text.trim() && { search: text.trim() }),
  ...(involvement !== 'all' && { involvement }),
});

const orders: Readonly<Record<EventOrder, Pick<GetEventsParams, 'sortBy' | 'sortOrder'>>> = {
  newest: { sortBy: 'startsAt', sortOrder: 'desc' },
  oldest: { sortBy: 'startsAt', sortOrder: 'asc' },
  'created-last': { sortBy: 'createdAt', sortOrder: 'desc' },
  'created-first': { sortBy: 'createdAt', sortOrder: 'asc' },
};

function paramsOf(conditions: SearchConditions): GetEventsParams {
  const { from, to } = periodOf(conditions);
  return {
    ...filterOf(conditions),
    ...(from !== null && { from: momentOf(from) }),
    ...(to !== null && { to: momentOf(to) }),
    ...orders[conditions.order],
  };
}
