import { RejectionReason } from './event-details';

export type RegistrationOutcome =
  { readonly status: 'approved' | 'cancelled' } | { readonly status: 'rejected'; readonly reason: RejectionReason };

interface Application {
  readonly id: string;
  readonly nickname: string;
}

/** An application that waits for a decision. */
export interface PendingRegistration extends Application {
  readonly createdAt: number;
}

export interface ResolvedRegistration extends Application {
  readonly resolvedAt: number;
  readonly outcome: RegistrationOutcome;
}

export type Decision = 'approve' | 'reject';

const rejections: Readonly<Record<RejectionReason, string>> = {
  byOrganizer: 'Отклонена',
  eventStarted: 'Отклонена: мероприятие началось',
  eventCancelled: 'Отклонена: мероприятие отменено',
};

export function outcomeText(outcome: RegistrationOutcome): string {
  switch (outcome.status) {
    case 'approved':
      return 'Подтверждена';
    case 'cancelled':
      return 'Отозвана';
    case 'rejected':
      return rejections[outcome.reason];
  }
}
