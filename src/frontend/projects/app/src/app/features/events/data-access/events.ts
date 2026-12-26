import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';

import { EventsService } from '../../../api';
import { Connection } from '../../../core/connection/connection';
import { EventDetails } from '../domain/event-details';
import { EventValues, SaveResult } from '../domain/event-values';
import { EventCalendar } from './event-calendar';
import { EventFinder } from './event-finder';
import { detailsOf, requestOf } from './event-mapping';
import { saveRefusal } from './event-refusals';

/**
 * The selected event and everything the user does with an event. An action ends when the event has been read again, also
 * after a refusal: its cause is a change that the page has not seen yet. The refusal is thrown.
 */
@Injectable()
export class Events {
  private readonly api = inject(EventsService);
  private readonly connection = inject(Connection);
  private readonly calendar = inject(EventCalendar);
  private readonly finder = inject(EventFinder);

  private openedId: string | null = null;
  /** The readings of the opened event by their order: a late answer does not replace a newer one. */
  private lastReading = 0;
  private shownReading = 0;
  private opened: Promise<void> = Promise.resolve();
  private readonly answer = signal<{ event: EventDetails | null } | null>(null);

  /** The opened event: `undefined` while it is loading, `null` when it is deleted or closed to the user. */
  readonly selected = computed(() => this.answer()?.event);

  /** Ends when the event is loaded; the same event is not loaded again. */
  open(id: string | null): Promise<void> {
    if (id !== this.openedId) {
      this.openedId = id;
      this.answer.set(null);
      this.opened = id === null ? Promise.resolve() : this.load(id).then(() => undefined);
    }
    return this.opened;
  }

  /**
   * Reads the opened event again without any action of the user. With `keep` it stays also when it is not available any
   * more: its form is open.
   */
  async update(keep: () => boolean): Promise<void> {
    if (this.openedId !== null) {
      await this.load(this.openedId, keep);
    }
  }

  /** Creates a draft. */
  async create(values: EventValues): Promise<SaveResult> {
    try {
      const { id } = await firstValueFrom(this.api.createEvent(requestOf(values)));
      void this.finder.refresh();
      return { status: 'saved', id };
    } catch (error) {
      return saveRefusal(error);
    }
  }

  /** After a refusal the event is not read again: the form with the changes of the user has to stay. */
  async save(id: string, values: EventValues): Promise<SaveResult> {
    try {
      await firstValueFrom(this.api.updateEvent(id, requestOf(values)));
    } catch (error) {
      return saveRefusal(error);
    }
    await this.refresh(id);
    return { status: 'saved', id };
  }

  publish(id: string): Promise<void> {
    return this.act(id, this.api.publishEvent(id));
  }

  openRegistration(id: string): Promise<void> {
    return this.act(id, this.api.openRegistration(id));
  }

  closeRegistration(id: string): Promise<void> {
    return this.act(id, this.api.closeRegistration(id));
  }

  apply(id: string): Promise<void> {
    return this.act(id, this.api.submitRegistration(id));
  }

  withdraw(id: string, registrationId: string): Promise<void> {
    return this.act(id, this.api.cancelRegistration(id, registrationId));
  }

  leave(id: string): Promise<void> {
    return this.act(id, this.api.leaveEvent(id));
  }

  cancel(id: string): Promise<void> {
    return this.act(id, this.api.cancelEvent(id));
  }

  delete(id: string): Promise<void> {
    return this.act(id, this.api.deleteEvent(id));
  }

  /** Also for what is done with the people of the event: it changes their number and maybe the rights of the user. */
  async act(id: string, request: Observable<unknown>): Promise<void> {
    try {
      await firstValueFrom(request);
    } finally {
      // Without an answer it is not known whether the action is done, so this waits for the connection
      await this.refresh(id);
    }
  }

  /** The timeline and the search have to know about the change even when another event is opened meanwhile. */
  private async refresh(id: string): Promise<void> {
    this.calendar.replace(id, await this.load(id));
    void this.finder.refresh();
  }

  private async load(id: string, keep = () => false): Promise<EventDetails | null> {
    const reading = ++this.lastReading;
    const event = await this.read(id);
    // Another event may have been opened meanwhile
    if (this.openedId === id && reading > this.shownReading && (event || !keep())) {
      this.shownReading = reading;
      this.answer.set({ event });
    }
    return event;
  }

  private async read(id: string): Promise<EventDetails | null> {
    const event = await this.connection.read(() => this.api.getEvent(id));
    return event ? detailsOf(event) : null;
  }
}
