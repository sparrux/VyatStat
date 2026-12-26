import { inject, Injectable, Signal } from '@angular/core';

import { Session } from '../../../core/auth/session';
import { EventDetails } from '../domain/event-details';
import { EventValues, rangeOfValues } from '../domain/event-values';
import { accessOf, SampleEvent } from './sample-events';
import { SampleState } from './sample-state';

/**
 * The events that the user can see and everything they do with an event. Sample data until the pages are connected to
 * the API (#68): a reload returns the first state.
 */
@Injectable({ providedIn: 'root' })
export class Events {
  private readonly session = inject(Session);
  private readonly state = inject(SampleState);
  private readonly events = this.state.events;

  readonly all: Signal<readonly EventDetails[]> = this.events.asReadonly();

  find(id: string): EventDetails | undefined {
    return this.events().find((event) => event.id === id);
  }

  /** Creates a draft and returns its id. */
  async create(values: EventValues): Promise<string> {
    await this.state.answer();
    const id = crypto.randomUUID();
    const draft: SampleEvent = {
      ...infoOf(values),
      id,
      createdAt: Date.now(),
      status: 'draft',
      participates: true,
      registrationIsOpen: false,
      creator: this.session.user()?.nickname ?? '',
      access: accessOf.creator,
      ownRegistration: null,
    };
    this.events.update((events) => [...events, draft]);
    return id;
  }

  save(id: string, values: EventValues): Promise<void> {
    return this.change(id, infoOf(values));
  }

  publish(id: string): Promise<void> {
    return this.change(id, { status: 'published' });
  }

  openRegistration(id: string): Promise<void> {
    return this.change(id, { registrationIsOpen: true });
  }

  closeRegistration(id: string): Promise<void> {
    return this.change(id, { registrationIsOpen: false });
  }

  async apply(id: string): Promise<void> {
    if (this.find(id)?.registrationPolicy !== 'auto') {
      await this.change(id, { ownRegistration: { status: 'pending' } });
      return;
    }
    await this.change(id, { participates: true, ownRegistration: { status: 'approved' } });
    this.state.admitSelf(id);
  }

  withdraw(id: string): Promise<void> {
    return this.change(id, { ownRegistration: { status: 'cancelled' } });
  }

  async leave(id: string): Promise<void> {
    await this.change(id, { participates: false, access: accessOf.guest });
    this.state.removeSelf(id);
  }

  async cancel(id: string): Promise<void> {
    await this.change(id, { status: 'cancelled', registrationIsOpen: false });
    this.state.reject(id, 'eventCancelled');
  }

  async delete(id: string): Promise<void> {
    await this.state.answer();
    this.events.update((events) => events.filter((event) => event.id !== id));
  }

  private async change(id: string, changes: Partial<EventDetails>): Promise<void> {
    await this.state.answer();
    this.state.changeEvent(id, changes);
  }
}

function infoOf(values: EventValues) {
  const range = rangeOfValues(values);
  if (!range) {
    throw new Error('The dates of the event are not valid');
  }
  const { name, description, timeZone, privacy, registrationPolicy } = values;
  return {
    name: name.trim(),
    description: description.trim(),
    startsAt: range.from,
    endsAt: range.to,
    timeZone,
    isPrivate: privacy === 'private',
    registrationPolicy,
  };
}
