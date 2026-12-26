import { EventAccess, EventDetails } from './event-details';
import { canAddMembers, canAssignRoles, canRemove, Member, roleChoices } from './members';
import { allPermissions, EventRole, joinPermissions, noPermissions, RoleKind } from './roles';

const role = (kind: RoleKind, permissions = noPermissions): EventRole => ({ id: kind, name: kind, kind, permissions });
const creatorRole = role('creator', allPermissions);
const organizerRole = role('organizer', { ...allPermissions, canManageRoles: false });
const customRole = role('custom', { ...noPermissions, canManageRoles: true });
const participantRole = role('participant');

const member = (id: string, roles: readonly EventRole[], isSelf = false): Member => ({
  id,
  nickname: id,
  isSelf,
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

describe('Changing members', () => {
  const participant = member('participant', [participantRole]);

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

    expect(canRemove(details, member('creator', [creatorRole, organizerRole]))).toBe(false);
    expect(canRemove(details, member('self', [organizerRole], true))).toBe(false);
  });
});

describe('Roles in the card of a member', () => {
  const roles = [creatorRole, organizerRole, participantRole, customRole];
  const locked = (access: Partial<EventAccess>, of: Member) =>
    Object.fromEntries(roleChoices(roles, event(access), of).map((choice) => [choice.role.id, !!choice.locked]));

  it('are locked when they give rights that the user does not have', () => {
    expect(locked(organizerRole.permissions, member('participant', [participantRole]))).toEqual({
      organizer: false,
      participant: false,
      custom: true,
    });
  });

  it('include the creator role only for the creator', () => {
    expect(locked(allPermissions, member('creator', [creatorRole, organizerRole]))).toEqual({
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
