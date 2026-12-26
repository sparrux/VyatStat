import {
  EventDetails as ApiEventDetails,
  EventSummary,
  OwnRegistration as ApiOwnRegistration,
} from '../../../api/model';
import { EventDetails, OwnRegistration } from '../domain/event-details';
import { EventItem } from '../domain/event-item';

// The answers of the API become the types of the domain here: the moments are numbers in it.

export const itemOf = ({ id, name, schedule, status, privacy, isMember }: EventSummary): EventItem => ({
  id,
  name,
  startsAt: Date.parse(schedule.startsAt),
  endsAt: Date.parse(schedule.endsAt),
  status,
  isPrivate: privacy === 'private',
  participates: isMember,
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

const registrationOf = ({ status, rejectionReason }: ApiOwnRegistration): OwnRegistration =>
  // The reason is there whenever the application is rejected
  status === 'rejected' ? { status, reason: rejectionReason ?? 'byOrganizer' } : { status };
