import { inject, Injectable, signal } from '@angular/core';

import { Session } from '../../../core/auth/session';
import { EventDetails } from '../domain/event-details';
import { EventValues, rangeOfValues } from '../domain/event-values';
import { accessOf, createSampleEvents } from './sample-events';

const answer = () => new Promise<void>((resolve) => setTimeout(resolve, 300));

/**
 * The events that the user can see and everything they do with an event. Sample data until the pages are connected to
 * the API (#68): a reload returns the first state.
 */
@Injectable({ providedIn: 'root' })
export class Events {
  private readonly session = inject(Session);
  private readonly events = signal(createSampleEvents(Date.now()));

  readonly all = this.events.asReadonly();

  find(id: string): EventDetails | undefined {
    return this.events().find((event) => event.id === id);
  }

  /** Creates a draft and returns its id. */
  async create(values: EventValues): Promise<string> {
    await answer();
    const id = crypto.randomUUID();
    const draft: EventDetails = {
      ...infoOf(values),
      id,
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

  apply(id: string): Promise<void> {
    return this.find(id)?.registrationPolicy === 'auto'
      ? this.change(id, { participates: true, ownRegistration: { status: 'approved' } })
      : this.change(id, { ownRegistration: { status: 'pending' } });
  }

  withdraw(id: string): Promise<void> {
    return this.change(id, { ownRegistration: { status: 'cancelled' } });
  }

  leave(id: string): Promise<void> {
    return this.change(id, { participates: false, access: accessOf.guest });
  }

  cancel(id: string): Promise<void> {
    return this.change(id, { status: 'cancelled', registrationIsOpen: false });
  }

  async delete(id: string): Promise<void> {
    await answer();
    this.events.update((events) => events.filter((event) => event.id !== id));
  }

  private async change(id: string, changes: Partial<EventDetails>): Promise<void> {
    await answer();
    this.events.update((events) =>
      events.map((event) => (event.id === id ? { ...event, ...changes } : event)).filter(isVisible),
    );
  }
}

/** A draft and a private event are only for their members and, a private one, for those who wait for a decision. */
const isVisible = ({ participates, status, isPrivate, ownRegistration }: EventDetails) =>
  participates || (status !== 'draft' && (!isPrivate || ownRegistration?.status === 'pending'));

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
