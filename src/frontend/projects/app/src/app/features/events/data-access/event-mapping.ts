import {
  CandidateSummary,
  EventDetails as ApiEventDetails,
  EventRequest,
  EventRoleKind,
  EventSummary,
  MemberSummary,
  OwnRegistration as ApiOwnRegistration,
  RegistrationSummary,
  RoleRequest,
  RoleSummary,
} from '../../../api/model';
import { EventDetails, OwnRegistration } from '../domain/event-details';
import { EventItem } from '../domain/event-item';
import { FoundEvent } from '../domain/event-search';
import { EventValues } from '../domain/event-values';
import { FoundUser, Member } from '../domain/members';
import { PendingRegistration, ResolvedRegistration } from '../domain/registrations';
import { RoleValues } from '../domain/role-values';
import { builtInRoles, EventRole } from '../domain/roles';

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

/** The server names the built-in roles in English. */
const roleNameOf = ({ name, kind }: { readonly name: string; readonly kind: EventRoleKind }): string =>
  kind === 'custom' ? name : builtInRoles[kind].name;

export const memberOf = ({ id, userId, nickname, roles }: MemberSummary, ownId: string | undefined): Member => ({
  id,
  nickname,
  isSelf: userId === ownId,
  roles: roles.map((role) => ({ id: role.id, name: roleNameOf(role), kind: role.kind })),
});

export const candidateOf = ({ userId, nickname, isMember }: CandidateSummary): FoundUser => ({
  id: userId,
  nickname,
  participates: isMember,
});

export const pendingOf = ({ id, nickname, createdAt }: RegistrationSummary): PendingRegistration => ({
  id,
  nickname,
  createdAt: Date.parse(createdAt),
});

export const resolvedOf = (registration: RegistrationSummary): ResolvedRegistration => {
  const { id, nickname, status, createdAt, resolvedAt, rejectionReason } = registration;
  return {
    ...{ id, nickname },
    // The moment and the reason are there whenever they are needed
    resolvedAt: Date.parse(resolvedAt ?? createdAt),
    outcome:
      status === 'rejected'
        ? { status, reason: rejectionReason ?? 'byOrganizer' }
        : { status: status === 'approved' ? 'approved' : 'cancelled' },
  };
};

export const roleOf = (role: RoleSummary): EventRole => ({
  id: role.id,
  name: roleNameOf(role),
  kind: role.kind,
  permissions: role.permissions,
});

/** A built-in role goes with the name that the server knows: it cannot be changed. */
export const roleRequestOf = (role: EventRole | null, { name, permissions }: RoleValues): RoleRequest => ({
  name: role && role.kind !== 'custom' ? builtInRoles[role.kind].serverName : name.trim(),
  permissions,
});
