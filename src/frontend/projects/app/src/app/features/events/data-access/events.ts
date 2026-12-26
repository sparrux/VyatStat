import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { EventsService } from '../../../api';
import { refusalOf } from '../../../core/api-errors';
import { Session } from '../../../core/auth/session';
import { Connection } from '../../../core/connection/connection';
import { EventDetails } from '../domain/event-details';
import { EventValues, rangeOfValues } from '../domain/event-values';
import { detailsOf } from './event-mapping';
import { accessOf, SampleEvent } from './sample-events';
import { SampleState } from './sample-state';

/**
 * The selected event and everything the user does with an event. The actions change only the sample data until they are
 * connected to the API (#68, stage 3).
 */
@Injectable()
export class Events {
  private readonly session = inject(Session);
  private readonly state = inject(SampleState);
  private readonly events = this.state.events;
  private readonly api = inject(EventsService);
  private readonly connection = inject(Connection);

  private openedId: string | null = null;
  private opened: Promise<void> = Promise.resolve();
  private readonly answer = signal<{ event: EventDetails | null } | null>(null);

  /** The opened event: `undefined` while it is loading, `null` when it is deleted or closed to the user. */
  readonly selected = computed(() => this.answer()?.event);

  /** Ends when the event is loaded; the same event is not loaded again. */
  open(id: string | null): Promise<void> {
    if (id !== this.openedId) {
      this.openedId = id;
      this.answer.set(null);
      this.opened = this.reload();
    }
    return this.opened;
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
    if (this.selected()?.registrationPolicy !== 'auto') {
      await this.change(id, { ownRegistration: { status: 'pending' } });
      return;
    }
    await this.change(id, { participates: true, ownRegistration: { status: 'approved' } });
    this.state.admitSelf(id);
    await this.reload();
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
    await this.reload();
  }

  private async reload(): Promise<void> {
    const id = this.openedId;
    if (id === null) {
      return;
    }
    const event = await this.read(id);
    // Another event may have been opened meanwhile
    if (this.openedId === id) {
      this.answer.set({ event });
    }
  }

  private async read(id: string): Promise<EventDetails | null> {
    try {
      return detailsOf(await this.connection.insist(() => firstValueFrom(this.api.getEvent(id))));
    } catch (error) {
      // Throws again what is not about a request
      refusalOf(error);
      return null;
    }
  }

  private async change(id: string, changes: Partial<EventDetails>): Promise<void> {
    await this.state.answer();
    this.state.changeEvent(id, changes);
    await this.reload();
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
