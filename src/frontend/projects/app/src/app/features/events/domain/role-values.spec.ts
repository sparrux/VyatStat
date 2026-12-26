import {
  canRemoveRole,
  canSwitch,
  permissionGroups,
  permissionsText,
  roleNameError,
  roleNote,
  sameRoleValues,
  valuesOfRole,
} from './role-values';
import { allPermissions, EventRole, noPermissions, RoleKind, RolePermissions } from './roles';

const role = (name: string, kind: RoleKind, permissions: Partial<RolePermissions> = {}): EventRole => ({
  id: name,
  name,
  kind,
  permissions: { ...noPermissions, ...permissions },
});
const creator = role('Создатель', 'creator', allPermissions);
const organizer = role('Организатор', 'organizer', { ...allPermissions, canManageRoles: false });
const participant = role('Участник', 'participant');
const cook = role('Повар', 'custom');
const instructor = role('Инструктор', 'custom', { canAddActors: true });
const roles = [creator, organizer, participant, cook, instructor];

/** The rights of a user who is not the creator. */
const deputy: RolePermissions = { ...noPermissions, canEditInfo: true, canManageRoles: true };

describe('Rights in the form of a role', () => {
  it('are all there, each one once', () => {
    const keys = permissionGroups.flatMap(({ permissions }) => permissions.map(({ key }) => key));

    expect([...keys].sort()).toEqual(Object.keys(allPermissions).sort());
  });

  it.each([
    [creator, 'Все права'],
    [organizer, '8 прав'],
    [instructor, '1 право'],
    [cook, 'Без прав'],
  ])('are counted in the list: $name', ({ permissions }, text) => {
    expect(permissionsText(permissions)).toBe(text);
  });

  it('can be switched only by those who have them', () => {
    expect(canSwitch(organizer, 'canEditInfo', deputy)).toBe(true);
    expect(canSwitch(organizer, 'canPublish', deputy)).toBe(false);
    expect(canSwitch(null, 'canPublish', deputy)).toBe(false);
  });

  it('of the creator cannot be switched at all', () => {
    expect(canSwitch(creator, 'canPublish', allPermissions)).toBe(false);
  });
});

describe('Deleting a role', () => {
  it.each([creator, organizer, participant])('is not possible for a built-in one: $name', (builtIn) => {
    expect(canRemoveRole(builtIn, allPermissions)).toBe(false);
  });

  it('needs all rights of the role', () => {
    expect(canRemoveRole(instructor, allPermissions)).toBe(true);
    expect(canRemoveRole(cook, deputy)).toBe(true);
    expect(canRemoveRole(instructor, deputy)).toBe(false);
  });
});

describe('Note in a role', () => {
  it('is absent when nothing is locked', () => {
    expect(roleNote(organizer, allPermissions)).toBeNull();
    expect(roleNote(null, allPermissions)).toBeNull();
  });

  it('explains what is locked', () => {
    expect(roleNote(creator, allPermissions)).toBe('У создателя всегда есть все права');
    expect(roleNote(cook, deputy)).toBe('Права, которых нет у вас, изменить нельзя');
    expect(roleNote(instructor, deputy)).toContain('удалить роль нельзя');
  });
});

describe('Name of a role', () => {
  it.each([
    ['', 'Введите название'],
    ['   ', 'Введите название'],
    ['я'.repeat(51), 'Не больше 50 символов'],
    [` ${'я'.repeat(50)} `, undefined],
    [' повар ', 'Такая роль уже есть'],
    ['ОРГАНИЗАТОР', 'Такая роль уже есть'],
    // The server knows the built-in roles by these names
    ['organizer', 'Такая роль уже есть'],
    ['Медик', undefined],
  ])('"%s"', (name, error) => {
    expect(roleNameError(name, null, roles)).toBe(error);
  });

  it('may stay the same or change its case', () => {
    expect(roleNameError('ПОВАР', cook, roles)).toBeUndefined();
  });
});

describe('Changes of a role', () => {
  it('do not include spaces around the name', () => {
    const saved = valuesOfRole(instructor);

    expect(sameRoleValues({ ...saved, name: ' Инструктор ' }, saved)).toBe(true);
    expect(sameRoleValues({ ...saved, name: 'Наставник' }, saved)).toBe(false);
    expect(sameRoleValues({ ...saved, permissions: noPermissions }, saved)).toBe(false);
    expect(sameRoleValues({ ...saved, permissions: allPermissions }, saved)).toBe(false);
  });
});
