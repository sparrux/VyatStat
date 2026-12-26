import { EventAccess, EventDetails } from './event-details';
import { canAddMembers, canAssignRoles, canRemove, compareMembers, Member, roleChoices } from './members';
import { allPermissions, EventRole, joinPermissions, noPermissions, RoleKind } from './roles';

const role = (kind: RoleKind, permissions = noPermissions): EventRole => ({ id: kind, name: kind, kind, permissions });
const creatorRole = role('creator', allPermissions);
const organizerRole = role('organizer', { ...allPermissions, canManageRoles: false });
const customRole = role('custom', { ...noPermissions, canManageRoles: true });
const participantRole = role('participant');

const member = (id: string, joinedAt: number, roles: readonly EventRole[], isSelf = false): Member => ({
  id,
  nickname: id,
  isSelf,
  joinedAt,
  roles,
});
const event = (access: Partial<EventAccess>, status: EventDetails['status'] = 'published'): EventDetails => ({
  id: 'hike',
  name: 'Поход',
  description: '',
  startsAt: 0,
  endsAt: 1,
  timeZone: 'UTC',
  status,
  isPrivate: false,
  participates: true,
  registrationIsOpen: false,
  registrationPolicy: 'manual',
  creator: 'Лиса',
  access: { ...noPermissions, isCreator: false, ...access },
  ownRegistration: null,
});

describe('Order of members', () => {
  it('goes by the highest role, then by the time of joining', () => {
    const members = [
      member('late participant', 9, [participantRole]),
      member('participant', 1, [participantRole]),
      member('cook', 8, [participantRole, customRole]),
      member('organizer', 7, [organizerRole]),
      member('creator', 6, [creatorRole, organizerRole]),
    ];

    expect(members.sort(compareMembers).map(({ id }) => id)).toEqual([
      'creator',
      'organizer',
      'cook',
      'participant',
      'late participant',
    ]);
  });
});

describe('Changing members', () => {
  const participant = member('participant', 1, [participantRole]);

  it.each(['draft', 'published', 'ongoing'] as const)('is possible in the status %s', (status) => {
    const details = event(allPermissions, status);

    expect([canAddMembers(details), canAssignRoles(details), canRemove(details, participant)]).toEqual([
      true,
      true,
      true,
    ]);
  });

  it.each(['completed', 'cancelled'] as const)('is not possible in the status %s', (status) => {
    const details = event(allPermissions, status);

    expect([canAddMembers(details), canAssignRoles(details), canRemove(details, participant)]).toEqual([
      false,
      false,
      false,
    ]);
  });

  it('needs the right for each action', () => {
    expect(canAddMembers(event({ canRemoveActors: true, canAssignRoles: true }))).toBe(false);
    expect(canAssignRoles(event({ canAddActors: true, canRemoveActors: true }))).toBe(false);
    expect(canRemove(event({ canAddActors: true, canAssignRoles: true }), participant)).toBe(false);
  });

  it('does not remove the creator and the user themselves', () => {
    const details = event(allPermissions);

    expect(canRemove(details, member('creator', 0, [creatorRole, organizerRole]))).toBe(false);
    expect(canRemove(details, member('self', 0, [organizerRole], true))).toBe(false);
  });
});

describe('Roles in the card of a member', () => {
  const roles = [creatorRole, organizerRole, participantRole, customRole];
  const locked = (access: Partial<EventAccess>, of: Member) =>
    Object.fromEntries(roleChoices(roles, event(access), of).map((choice) => [choice.role.id, !!choice.locked]));

  it('are locked when they give rights that the user does not have', () => {
    expect(locked(organizerRole.permissions, member('participant', 1, [participantRole]))).toEqual({
      organizer: false,
      participant: false,
      custom: true,
    });
  });

  it('include the creator role only for the creator', () => {
    expect(locked(allPermissions, member('creator', 1, [creatorRole, organizerRole]))).toEqual({
      creator: true,
      organizer: false,
      participant: false,
      custom: false,
    });
  });
});

describe('Rights of several roles', () => {
  it('are joined', () => {
    const joined = joinPermissions([
      { ...noPermissions, canCancel: true },
      { ...noPermissions, canPublish: true },
    ]);

    expect(joined).toEqual({ ...noPermissions, canCancel: true, canPublish: true });
  });
});
