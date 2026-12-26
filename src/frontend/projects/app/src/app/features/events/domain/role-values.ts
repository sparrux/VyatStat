import { ActionResult } from './action-result';
import { counted } from './date-text';
import {
  allPermissions,
  builtInRoles,
  EventRole,
  includesPermissions,
  noPermissions,
  Permission,
  RolePermissions,
} from './roles';

export const MAX_ROLE_NAME_LENGTH = 50;

/** What is edited in a role. */
export interface RoleValues {
  /** Only an own role can be renamed. */
  readonly name: string;
  readonly permissions: RolePermissions;
}

/** What the page does with the roles; every promise ends when the list has changed. */
export interface RoleCommands {
  /** Without a role it creates one. */
  readonly save: (role: EventRole | null, values: RoleValues) => Promise<ActionResult>;
  readonly remove: (role: EventRole) => Promise<ActionResult>;
}

interface PermissionGroup {
  readonly name: string;
  readonly permissions: readonly { readonly key: Permission; readonly label: string }[];
}

/** Every right in the order of the form. */
export const permissionGroups: readonly PermissionGroup[] = [
  {
    name: 'Мероприятие',
    permissions: [
      { key: 'canEditInfo', label: 'Редактировать информацию' },
      { key: 'canPublish', label: 'Публиковать' },
      { key: 'canCancel', label: 'Отменять' },
    ],
  },
  {
    name: 'Регистрация',
    permissions: [
      { key: 'canChangeRegistrationStatus', label: 'Открывать и закрывать' },
      { key: 'canManageRegistrations', label: 'Рассматривать заявки' },
    ],
  },
  {
    name: 'Участники',
    permissions: [
      { key: 'canAddActors', label: 'Добавлять' },
      { key: 'canRemoveActors', label: 'Удалять' },
    ],
  },
  {
    name: 'Роли',
    permissions: [
      { key: 'canAssignRoles', label: 'Назначать участникам' },
      { key: 'canManageRoles', label: 'Создавать, изменять и удалять' },
    ],
  },
];

/** How much a role allows, in the list of roles. */
export function permissionsText(permissions: RolePermissions): string {
  const count = Object.values(permissions).filter(Boolean).length;
  if (count === 0) {
    return 'Без прав';
  }
  return includesPermissions(permissions, allPermissions) ? 'Все права' : counted(count, 'право', 'права', 'прав');
}

export const valuesOfRole = (role: EventRole | null): RoleValues => ({
  name: role?.name ?? '',
  permissions: { ...(role?.permissions ?? noPermissions) },
});

/** A built-in role keeps its name. */
export const canRename = (role: EventRole | null): boolean => !role || role.kind === 'custom';

/** Nobody changes the creator role; in the others the user switches only the rights they have. */
export const canSwitch = (role: EventRole | null, permission: Permission, access: RolePermissions): boolean =>
  role?.kind !== 'creator' && access[permission];

/** Deleting takes away all rights of the role, so the user must have them. */
export const canRemoveRole = (role: EventRole, access: RolePermissions): boolean =>
  role.kind === 'custom' && includesPermissions(access, role.permissions);

/** Why something in the role is locked. */
export function roleNote(role: EventRole | null, access: RolePermissions): string | null {
  if (role?.kind === 'creator') {
    return 'У создателя всегда есть все права';
  }
  if (role?.kind === 'custom' && !canRemoveRole(role, access)) {
    return 'В роли есть права, которых нет у вас: изменить их и удалить роль нельзя';
  }
  return includesPermissions(access, allPermissions) ? null : 'Права, которых нет у вас, изменить нельзя';
}

const sameText = (a: string, b: string) => a.toLowerCase() === b.toLowerCase();

/** A built-in role takes two names: the one on the screen and the one that the server compares with. */
const namesOf = ({ name, kind }: EventRole): readonly string[] =>
  kind === 'custom' ? [name] : [name, builtInRoles[kind].serverName];

/** The name is compared with the other roles without regard to case, as on the server. */
export function roleNameError(name: string, role: EventRole | null, roles: readonly EventRole[]): string | undefined {
  const trimmed = name.trim();
  if (!trimmed) {
    return 'Введите название';
  }
  if (trimmed.length > MAX_ROLE_NAME_LENGTH) {
    return `Не больше ${String(MAX_ROLE_NAME_LENGTH)} символов`;
  }
  return roles.some((other) => other.id !== role?.id && namesOf(other).some((taken) => sameText(taken, trimmed)))
    ? 'Такая роль уже есть'
    : undefined;
}

export const sameRoleValues = (a: RoleValues, b: RoleValues): boolean =>
  a.name.trim() === b.name.trim() &&
  includesPermissions(a.permissions, b.permissions) &&
  includesPermissions(b.permissions, a.permissions);
