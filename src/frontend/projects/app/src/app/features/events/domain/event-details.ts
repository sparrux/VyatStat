import { EventItem } from './event-item';

export type EventPrivacy = 'public' | 'private';
export type RegistrationPolicy = 'manual' | 'auto';
export type RejectionReason = 'byOrganizer' | 'eventStarted' | 'eventCancelled';

/** What the user may do. The rights do not depend on the status of the event. */
export interface EventAccess {
  readonly isCreator: boolean;
  readonly canEditInfo: boolean;
  readonly canPublish: boolean;
  readonly canCancel: boolean;
  readonly canChangeRegistrationStatus: boolean;
}

/** The latest application of the user. */
export type OwnRegistration =
  | { readonly status: 'pending' | 'approved' | 'cancelled' }
  | { readonly status: 'rejected'; readonly reason: RejectionReason };

/** Everything about the event under the timeline. */
export interface EventDetails extends EventItem {
  readonly description: string;
  /** The IANA time zone of the place. */
  readonly timeZone: string;
  readonly registrationIsOpen: boolean;
  readonly registrationPolicy: RegistrationPolicy;
  /** The nickname. */
  readonly creator: string;
  readonly access: EventAccess;
  readonly ownRegistration: OwnRegistration | null;
}
