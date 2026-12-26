import { ActionResult } from './action-result';
import { EventDetails } from './event-details';
import { EventRole, includesPermissions, MemberRole } from './roles';

export interface Member {
  readonly id: string;
  readonly nickname: string;
  /** The member is the current user. */
  readonly isSelf: boolean;
  /** Never empty. */
  readonly roles: readonly MemberRole[];
}

/** A user in the search of the card "Добавить". */
export interface FoundUser {
  readonly id: string;
  readonly nickname: string;
  /** Already a member of the event. */
  readonly participates: boolean;
}

/** What the page does with the members; every promise ends when the list has changed. */
export interface MemberCommands {
  readonly add: (user: FoundUser) => Promise<ActionResult>;
  readonly assignRoles: (member: Member, roleIds: readonly string[]) => Promise<ActionResult>;
  readonly remove: (member: Member) => Promise<ActionResult>;
}

/** The members of a finished event are its history. */
const isOver = ({ status }: EventDetails) => status === 'completed' || status === 'cancelled';

export const canAddMembers = (event: EventDetails): boolean => event.access.canAddActors && !isOver(event);

export const canAssignRoles = (event: EventDetails): boolean => event.access.canAssignRoles && !isOver(event);

/** The user leaves an event from its menu, so they do not remove themselves. */
export const canRemove = (event: EventDetails, { isSelf, roles }: Member): boolean =>
  event.access.canRemoveActors && !isOver(event) && !isSelf && roles.every(({ kind }) => kind !== 'creator');

export interface RoleChoice {
  readonly role: EventRole;
  /** Why the role can be neither given nor taken away. */
  readonly locked: string | undefined;
}

/** The roles in the card of a member. The creator role is only on the card of the creator. */
export function roleChoices(roles: readonly EventRole[], { access }: EventDetails, member: Member): RoleChoice[] {
  return roles
    .filter((role) => role.kind !== 'creator' || member.roles.some(({ id }) => id === role.id))
    .map((role) => ({
      role,
      locked:
        role.kind === 'creator'
          ? 'Эту роль нельзя снять'
          : includesPermissions(access, role.permissions)
            ? undefined
            : 'В этой роли есть права, которых нет у вас',
    }));
}
