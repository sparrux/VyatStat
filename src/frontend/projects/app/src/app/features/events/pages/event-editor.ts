import { computed, linkedSignal, signal } from '@angular/core';

import { EventDetails } from '../domain/event-details';
import { EventStatus } from '../domain/event-item';
import {
  EventValues,
  localDates,
  lockReason,
  newEventValues,
  rangeOfValues,
  sameValues,
  valuesOf,
} from '../domain/event-values';
import { TimeRange } from '../domain/time';
import { FormEvent } from '../domain/timeline/event-dates';

interface Subject {
  readonly eventId: string | null;
  readonly status: EventStatus | null;
  readonly initial: EventValues;
}

/** The event that is open in the form. The form and the timeline change the same values. */
export class EventEditor {
  private readonly subject = signal<Subject | null>(null);
  readonly values = signal<EventValues>(newEventValues({ from: 0, to: 0 }));

  readonly isOpen = computed(() => this.subject() !== null);
  /** `null` while the event is being created. */
  readonly eventId = computed(() => this.subject()?.eventId ?? null);
  readonly status = computed(() => this.subject()?.status ?? null);
  readonly isNew = computed(() => this.isOpen() && this.eventId() === null);
  readonly changed = computed(() => {
    const subject = this.subject();
    return subject !== null && !sameValues(subject.initial, this.values());
  });

  /** While the dates in the fields are wrong or not finished, the bar stays where it was. */
  private readonly range = linkedSignal<{ subject: Subject | null; values: EventValues }, TimeRange | null>({
    source: () => ({ subject: this.subject(), values: this.values() }),
    computation: ({ subject, values }, previous) =>
      rangeOfValues(values) ??
      (previous?.source.subject === subject ? previous.value : null) ??
      (subject && rangeOfValues(subject.initial)),
  });
  /** The bar on the timeline. */
  readonly bar = computed<FormEvent | null>(() => {
    const range = this.range();
    return this.isOpen() && range
      ? {
          eventId: this.eventId(),
          name: this.values().name.trim() || 'Новое мероприятие',
          startsAt: range.from,
          endsAt: range.to,
          locked: lockReason(this.status()) !== undefined,
        }
      : null;
  });

  create(range: TimeRange): void {
    if (this.isNew()) {
      this.setDates(range);
      return;
    }
    this.open(null, null, newEventValues(range));
  }

  edit(event: EventDetails): void {
    this.open(event.id, event.status, valuesOf(event));
  }

  setDates(range: TimeRange): void {
    this.values.update((values) => ({ ...values, ...localDates(range, values.timeZone) }));
  }

  close(): void {
    this.subject.set(null);
  }

  private open(eventId: string | null, status: EventStatus | null, initial: EventValues): void {
    this.values.set(initial);
    this.subject.set({ eventId, status, initial });
  }
}
