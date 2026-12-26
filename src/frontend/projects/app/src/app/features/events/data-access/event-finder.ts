import { computed, inject, Injectable, signal } from '@angular/core';

import { EventOrder, FoundEvent, isNarrowed, periodOf, SearchConditions } from '../domain/event-search';
import { PagedList } from './paged-list';
import { SampleEvent } from './sample-events';
import { createSamplePeople } from './sample-people';
import { SampleState } from './sample-state';

/** The list of the search. Sample data until the pages are connected to the API (#68). */
@Injectable({ providedIn: 'root' })
export class EventFinder {
  private readonly state = inject(SampleState);

  /** The conditions of the last search that has got its answer. */
  private readonly applied = signal<SearchConditions | null>(null);
  private requested: SearchConditions | null = null;

  private readonly matching = computed(() => {
    const conditions = this.applied();
    return conditions && this.state.events().filter(matches(conditions)).sort(comparers[conditions.order]);
  });

  readonly events = new PagedList<FoundEvent>(
    computed(() => this.matching()?.map((event) => this.found(event)) ?? null),
    () => this.state.answer(),
  );

  /** Everything that is found, not only the loaded part of the list; `null` when nothing is being looked for. */
  readonly foundIds = computed<ReadonlySet<string> | null>(() => {
    const conditions = this.applied();
    return conditions && isNarrowed(conditions) ? new Set(this.matching()?.map(({ id }) => id)) : null;
  });

  /** Until the answer comes, the events of the previous search stay. */
  async search(conditions: SearchConditions): Promise<void> {
    this.requested = conditions;
    await this.state.answer();
    if (this.requested === conditions) {
      this.events.reset();
      this.applied.set(conditions);
    }
  }

  private found(event: SampleEvent): FoundEvent {
    const people = this.state.people().get(event.id) ?? createSamplePeople(event, Date.now());
    return { ...event, memberCount: people.members.length };
  }
}

function matches(conditions: SearchConditions): (event: SampleEvent) => boolean {
  const text = conditions.text.trim().toLowerCase();
  const { from, to } = periodOf(conditions);
  return ({ name, startsAt, endsAt, status, participates, ownRegistration }) =>
    name.toLowerCase().includes(text) &&
    (from === null || endsAt > from) &&
    (to === null || startsAt < to) &&
    {
      // Drafts are not in the common list
      all: status !== 'draft',
      member: participates,
      applied: ownRegistration?.status === 'pending',
    }[conditions.involvement];
}

const oldest = (a: SampleEvent, b: SampleEvent) => a.startsAt - b.startsAt || (a.id < b.id ? -1 : 1);
const createdFirst = (a: SampleEvent, b: SampleEvent) => a.createdAt - b.createdAt || (a.id < b.id ? -1 : 1);

const comparers: Readonly<Record<EventOrder, typeof oldest>> = {
  newest: (a, b) => oldest(b, a),
  oldest,
  'created-last': (a, b) => createdFirst(b, a),
  'created-first': createdFirst,
};
