import { menuItems, nextStep, rejectionText } from './event-actions';
import { EventAccess, EventDetails } from './event-details';
import { allPermissions, noPermissions } from './roles';

const guest: EventAccess = { ...noPermissions, isCreator: false };
const organizer: EventAccess = { ...allPermissions, isCreator: false };

const event = (changes: Partial<EventDetails>): EventDetails => ({
  id: 'hike',
  name: 'Поход',
  description: '',
  startsAt: 0,
  endsAt: 1,
  timeZone: 'UTC',
  status: 'published',
  isPrivate: false,
  participates: false,
  registrationIsOpen: false,
  registrationPolicy: 'manual',
  creator: 'Лиса',
  access: guest,
  ownRegistration: null,
  ...changes,
});
const asOrganizer = (changes: Partial<EventDetails>) => event({ participates: true, access: organizer, ...changes });
const asCreator = (changes: Partial<EventDetails>) =>
  event({ participates: true, access: { ...organizer, isCreator: true }, ...changes });
const asParticipant = (changes: Partial<EventDetails>) => event({ participates: true, ...changes });

const withoutRoles = asOrganizer({ access: { ...organizer, canManageRoles: false } });

describe('Next step of the user', () => {
  it.each([
    ['guest', event({}), { kind: 'registration-closed' }],
    ['guest, open', event({ registrationIsOpen: true }), { kind: 'action', action: 'apply' }],
    ['guest, ongoing', event({ status: 'ongoing' }), null],
    ['participant', asParticipant({}), { kind: 'participates' }],
    ['participant, completed', asParticipant({ status: 'completed' }), { kind: 'participates' }],
    ['participant, draft', asParticipant({ status: 'draft' }), null],
    ['organizer, draft', asOrganizer({ status: 'draft' }), { kind: 'action', action: 'publish' }],
    ['organizer', asOrganizer({}), { kind: 'action', action: 'open-registration' }],
    ['organizer, open', asOrganizer({ registrationIsOpen: true }), null],
    ['organizer, ongoing', asOrganizer({ status: 'ongoing' }), null],
  ])('%s', (_, details, step) => {
    expect(nextStep(details)).toEqual(step);
  });

  it('waits for the decision also when the registration is closed', () => {
    expect(nextStep(event({ ownRegistration: { id: 'own', status: 'pending' } }))).toEqual({ kind: 'waiting' });
  });

  it('lets a rejected user apply again and tells the reason', () => {
    const rejected = event({
      registrationIsOpen: true,
      ownRegistration: { id: 'own', status: 'rejected', reason: 'byOrganizer' },
    });

    expect(nextStep(rejected)).toEqual({ kind: 'action', action: 'apply' });
    expect(rejectionText(rejected)).toBe('Организатор отклонил вашу заявку');
    expect(rejectionText({ ...rejected, participates: true })).toBeNull();
  });
});

describe('Menu of an event', () => {
  it.each([
    ['guest', event({}), []],
    ['participant', asParticipant({}), ['leave']],
    ['participant, completed', asParticipant({ status: 'completed' }), []],
    [
      'organizer',
      asOrganizer({ registrationIsOpen: true }),
      ['edit', 'requests', 'roles', 'close-registration', 'leave', 'cancel'],
    ],
    ['organizer, ongoing', asOrganizer({ status: 'ongoing' }), ['edit', 'requests', 'roles', 'leave', 'cancel']],
    ['without the right to change roles', withoutRoles, ['edit', 'requests', 'leave', 'cancel']],
    ['creator, draft', asCreator({ status: 'draft' }), ['edit', 'roles', 'delete']],
    ['creator', asCreator({}), ['edit', 'requests', 'roles', 'cancel', 'delete']],
    ['creator, cancelled', asCreator({ status: 'cancelled' }), ['requests', 'delete']],
  ])('%s', (_, details, actions) => {
    expect(menuItems(details)).toEqual(actions);
  });
});
