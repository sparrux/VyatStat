export interface RolePermissions {
  readonly canEditInfo: boolean;
  readonly canPublish: boolean;
  readonly canCancel: boolean;
  readonly canChangeRegistrationStatus: boolean;
  readonly canManageRegistrations: boolean;
  readonly canAddActors: boolean;
  readonly canRemoveActors: boolean;
  readonly canAssignRoles: boolean;
  readonly canManageRoles: boolean;
}

export const allPermissions: RolePermissions = {
  canEditInfo: true,
  canPublish: true,
  canCancel: true,
  canChangeRegistrationStatus: true,
  canManageRegistrations: true,
  canAddActors: true,
  canRemoveActors: true,
  canAssignRoles: true,
  canManageRoles: true,
};

export type Permission = keyof RolePermissions;

const names = Object.keys(allPermissions) as Permission[];

/** The rights that at least one of the roles gives. */
export const joinPermissions = (all: readonly RolePermissions[]): RolePermissions =>
  Object.fromEntries(names.map((name) => [name, all.some((permissions) => permissions[name])])) as Record<
    Permission,
    boolean
  >;

export const noPermissions = joinPermissions([]);

/** Whether the own rights include every right of a role: only such a role can be given and taken away. */
export const includesPermissions = (own: RolePermissions, role: RolePermissions): boolean =>
  names.every((name) => own[name] || !role[name]);

/** The roles of every event: the name on the screen and the one that the server knows. */
export const builtInRoles = {
  creator: { name: 'Создатель', serverName: 'Creator' },
  organizer: { name: 'Организатор', serverName: 'Organizer' },
  participant: { name: 'Участник', serverName: 'Participant' },
} as const;

export type RoleKind = keyof typeof builtInRoles | 'custom';

export interface MemberRole {
  readonly id: string;
  readonly name: string;
  readonly kind: RoleKind;
}

export interface EventRole extends MemberRole {
  readonly permissions: RolePermissions;
}
