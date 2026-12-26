import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { EventsService } from '../../../api';
import { GetEventsParams, PagedResultOfEventSummary } from '../../../api/model';
import { refusalOf } from '../../../core/api-errors';
import { Connection } from '../../../core/connection/connection';

/** Reads the list of the events (`GET /api/events`) for the timeline and the search. */
@Injectable({ providedIn: 'root' })
export class EventListReader {
  private readonly api = inject(EventsService);
  private readonly connection = inject(Connection);

  /**
   * Without the connection it waits. `undefined` after a refusal: the list is refused only when the session or the
   * nickname is gone, and then the page is already being left.
   */
  async read(params: GetEventsParams): Promise<PagedResultOfEventSummary | undefined> {
    try {
      return await this.connection.insist(() => firstValueFrom(this.api.getEvents(params)));
    } catch (error) {
      // Throws again what is not about a request
      refusalOf(error);
      return undefined;
    }
  }
}

export const momentOf = (time: number) => new Date(time).toISOString();
