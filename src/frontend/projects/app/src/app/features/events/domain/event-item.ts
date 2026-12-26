export type EventStatus = 'draft' | 'published' | 'ongoing' | 'completed' | 'cancelled';

/** An event as the lists and the timeline show it. The moments are milliseconds, as in `Date.now()`. */
export interface EventItem {
  readonly id: string;
  readonly name: string;
  readonly startsAt: number;
  readonly endsAt: number;
  readonly status: EventStatus;
  readonly isPrivate: boolean;
  /** The current user is a member of the event. */
  readonly participates: boolean;
}

/** The closest events on both sides of a range without events. */
export interface Neighbours {
  readonly previous: EventItem | null;
  readonly next: EventItem | null;
}

export const statusNames: Readonly<Record<EventStatus, string>> = {
  draft: 'Черновик',
  published: 'Опубликовано',
  ongoing: 'Проводится',
  completed: 'Завершено',
  cancelled: 'Отменено',
};
