import {
  EventDetails as ApiEventDetails,
  EventRequest,
  EventSummary,
  OwnRegistration as ApiOwnRegistration,
} from '../../../api/model';
import { EventDetails, OwnRegistration } from '../domain/event-details';
import { EventItem } from '../domain/event-item';
import { FoundEvent } from '../domain/event-search';
import { EventValues } from '../domain/event-values';

// The answers of the API become the types of the domain here, and the form becomes a request. The moments are numbers
// in the domain.

export const itemOf = ({ id, name, schedule, status, privacy, isMember }: EventSummary): EventItem => ({
  id,
  name,
  startsAt: Date.parse(schedule.startsAt),
  endsAt: Date.parse(schedule.endsAt),
  status,
  isPrivate: privacy === 'private',
  participates: isMember,
});

export const foundOf = (event: EventSummary): FoundEvent => ({
  ...itemOf(event),
  registrationIsOpen: event.registrationStatus === 'open',
  memberCount: event.memberCount,
});

export function detailsOf(event: ApiEventDetails): EventDetails {
  const { isMember, ...access } = event.access;
  return {
    ...itemOf({ ...event, isMember, memberCount: 0 }),
    description: event.description,
    timeZone: event.schedule.timeZoneId,
    registrationIsOpen: event.registrationStatus === 'open',
    registrationPolicy: event.registrationPolicy,
    creator: event.creatorNickname,
    access,
    ownRegistration: event.ownRegistration && registrationOf(event.ownRegistration),
  };
}

const registrationOf = ({ id, status, rejectionReason }: ApiOwnRegistration): OwnRegistration =>
  // The reason is there whenever the application is rejected
  status === 'rejected' ? { id, status, reason: rejectionReason ?? 'byOrganizer' } : { id, status };

/** The server finds the moments itself: the dates go as the clocks at the place show them. */
export const requestOf = (values: EventValues): EventRequest => ({
  name: values.name.trim(),
  description: values.description.trim(),
  schedule: { startsAt: values.startsAt, endsAt: values.endsAt, timeZoneId: values.timeZone },
  privacy: values.privacy,
  registrationPolicy: values.registrationPolicy,
});
