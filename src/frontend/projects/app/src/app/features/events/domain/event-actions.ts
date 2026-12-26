import { EventDetails, RejectionReason } from './event-details';

export type EventAction =
  | 'publish'
  | 'open-registration'
  | 'close-registration'
  | 'apply'
  | 'withdraw'
  | 'edit'
  | 'leave'
  | 'cancel'
  | 'delete';

/** These cards open in the menu itself. */
export type MenuSection = 'requests' | 'roles';

export type MenuItem = EventAction | MenuSection;

/** What stands in the place of the main button: the next step of the user, or a note when there is no step. */
export type NextStep =
  | { readonly kind: 'action'; readonly action: EventAction }
  | { readonly kind: 'waiting' }
  | { readonly kind: 'participates' }
  | { readonly kind: 'registration-closed' };

export function nextStep(event: EventDetails): NextStep | null {
  const { status, access, participates, registrationIsOpen, ownRegistration } = event;
  if (!participates) {
    if (ownRegistration?.status === 'pending') {
      return { kind: 'waiting' };
    }
    if (status !== 'published') {
      return null;
    }
    return registrationIsOpen ? { kind: 'action', action: 'apply' } : { kind: 'registration-closed' };
  }
  if (status === 'draft') {
    return access.canPublish ? { kind: 'action', action: 'publish' } : null;
  }
  if (!access.canChangeRegistrationStatus) {
    return { kind: 'participates' };
  }
  return status === 'published' && !registrationIsOpen ? { kind: 'action', action: 'open-registration' } : null;
}

/** The items of the menu "⋯" in their order. The step of the main button is not repeated. */
export function menuItems({ status, access, participates, registrationIsOpen }: EventDetails): MenuItem[] {
  const isOver = status === 'completed' || status === 'cancelled';
  const available: Partial<Record<MenuItem, boolean>> = {
    edit: access.canEditInfo && !isOver,
    // A draft has no applications yet; a finished event keeps their history
    requests: access.canManageRegistrations && status !== 'draft',
    roles: access.canManageRoles && !isOver,
    'close-registration': access.canChangeRegistrationStatus && registrationIsOpen,
    leave: participates && !access.isCreator && !isOver,
    cancel: access.canCancel && (status === 'published' || status === 'ongoing'),
    delete: access.isCreator,
  };
  return (Object.keys(available) as MenuItem[]).filter((item) => available[item]);
}

const rejections: Readonly<Record<RejectionReason, string>> = {
  byOrganizer: 'Организатор отклонил вашу заявку',
  eventStarted: 'Заявка отклонена: мероприятие началось раньше, чем её рассмотрели',
  eventCancelled: 'Заявка отклонена: мероприятие отменено',
};

/** Why the user has not been accepted, if this is how their last application ended. */
export function rejectionText({ participates, ownRegistration }: EventDetails): string | null {
  return !participates && ownRegistration?.status === 'rejected' ? rejections[ownRegistration.reason] : null;
}
