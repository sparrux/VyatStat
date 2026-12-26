import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, fn, screen, waitFor, within } from 'storybook/test';

import { ActionResult } from '../../domain/action-result';
import { EventAccess, EventDetails } from '../../domain/event-details';
import { LoadedList } from '../../domain/loaded-list';
import { FoundUser, Member } from '../../domain/members';
import { allPermissions, EventRole, noPermissions } from '../../domain/roles';
import { EventMembers } from './event-members';

const guest: EventAccess = { ...noPermissions, isCreator: false };
const organizer: EventAccess = { ...allPermissions, canManageRoles: false, isCreator: false };

const event = (access: EventAccess): EventDetails => ({
  id: 'hike',
  name: 'Зимний поход',
  description: '',
  startsAt: 0,
  endsAt: 1,
  timeZone: 'UTC',
  status: 'published',
  isPrivate: false,
  participates: true,
  registrationIsOpen: true,
  registrationPolicy: 'manual',
  creator: 'Лиса',
  access,
  ownRegistration: null,
});

const roles: readonly EventRole[] = [
  { id: 'creator', name: 'Создатель', kind: 'creator', permissions: allPermissions },
  { id: 'organizer', name: 'Организатор', kind: 'organizer', permissions: organizer },
  { id: 'participant', name: 'Участник', kind: 'participant', permissions: noPermissions },
  { id: 'deputy', name: 'Заместитель', kind: 'custom', permissions: { ...noPermissions, canManageRoles: true } },
];
const member = (nickname: string, roleIds: readonly string[], isSelf = false): Member => ({
  id: nickname,
  nickname,
  isSelf,
  roles: roles.filter(({ id }) => roleIds.includes(id)),
});
const all = <T>(items: readonly T[]): LoadedList<T> => ({ items, total: items.length });

const members = [
  member('Лиса', ['creator', 'organizer']),
  member('Север', ['organizer'], true),
  member('Барс', ['deputy']),
  member('Очень длинный никнейм 24', ['participant']),
];
const users: readonly FoundUser[] = [
  { id: 'Барс', nickname: 'Барс', participates: true },
  { id: 'Вереск', nickname: 'Вереск', participates: false },
];

const done: ActionResult = { done: true, failure: null };
const refused = (failure: string): ActionResult => ({ done: false, failure });

const meta: Meta<EventMembers> = {
  title: 'Мероприятия/Участники',
  component: EventMembers,
  args: {
    event: event(organizer),
    members: all(members),
    roles,
    users: all(users),
    commands: {
      add: fn(() => Promise.resolve(done)),
      assignRoles: fn(() => Promise.resolve(done)),
      remove: fn(() => Promise.resolve(done)),
    },
    more: fn(),
    searched: fn(),
    moreUsers: fn(),
  },
  render: (args) => ({
    props: args,
    template: `
      <div style="max-width: 20rem; min-height: 34rem">
        <app-event-members
          [event]="event" [members]="members" [roles]="roles" [users]="users" [commands]="commands"
          (more)="more()" (searched)="searched($event)" (moreUsers)="moreUsers()"
        />
      </div>`,
  }),
};

export default meta;

type Story = StoryObj<EventMembers>;

export const Participant: Story = {
  name: 'Без прав',
  args: { event: event(guest) },
  play: async ({ canvas }) => {
    await expect(canvas.getByRole('heading', { name: '4 участника' })).toBeVisible();
    await expect(canvas.getByText('Север (вы)')).toBeVisible();
    await expect(canvas.queryByRole('button')).toBeNull();
  },
};

export const Loading: Story = {
  name: 'Загрузка',
  args: { members: null },
};

export const LongList: Story = {
  name: 'Загружена часть списка',
  args: { members: { items: members, total: 60 } },
  play: async ({ args }) => {
    await waitFor(() => expect(args.more).toHaveBeenCalled());
  },
};

export const Roles: Story = {
  name: 'Роли участника',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Изменить: Очень длинный никнейм 24' }));
    const card = within(await screen.findByRole('dialog', { name: 'Очень длинный никнейм 24' }));

    // It gives a right that the organizer does not have
    await expect(card.getByRole('checkbox', { name: 'Заместитель' })).toBeDisabled();
    await expect(card.queryByRole('button', { name: 'Сохранить' })).toBeNull();

    await userEvent.click(card.getByRole('checkbox', { name: 'Участник' }));
    await expect(await card.findByText('Нужна хотя бы одна роль')).toBeInTheDocument();
    await expect(card.queryByRole('button', { name: 'Сохранить' })).toBeNull();

    await userEvent.click(card.getByRole('checkbox', { name: 'Организатор' }));
    await userEvent.click(await card.findByRole('button', { name: 'Сохранить' }));

    await expect(args.commands.assignRoles).toHaveBeenCalledWith(members[3], ['organizer']);
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
  },
};

export const Creator: Story = {
  name: 'Карточка создателя',
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Изменить: Лиса' }));
    const card = within(await screen.findByRole('dialog', { name: 'Лиса' }));

    await expect(card.getByRole('checkbox', { name: 'Создатель' })).toBeDisabled();
    await expect(card.queryByRole('button', { name: 'Удалить из мероприятия' })).toBeNull();
  },
};

export const Adding: Story = {
  name: 'Добавление',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Добавить' }));
    const card = within(await screen.findByRole('dialog', { name: 'Добавить участника' }));
    await expect(args.searched).toHaveBeenCalledWith('');
    await waitFor(() => expect(card.getByRole('searchbox', { name: 'Никнейм' })).toHaveFocus());

    await userEvent.keyboard('вер');
    await waitFor(() => expect(args.searched).toHaveBeenLastCalledWith('вер'));
    // Only when the user has stopped typing
    await expect(args.searched).toHaveBeenCalledTimes(2);

    await userEvent.click(card.getByRole('button', { name: /Барс/ }));
    await userEvent.click(card.getByRole('button', { name: /Вереск/ }));

    await expect(args.commands.add).toHaveBeenCalledTimes(1);
    await expect(args.commands.add).toHaveBeenCalledWith(users[1]);
    await expect(screen.getByRole('dialog', { name: 'Добавить участника' })).toBeVisible();
  },
};

export const Refused: Story = {
  name: 'Сервер отказал',
  args: {
    commands: {
      add: () => Promise.resolve(refused('Этот пользователь уже участвует')),
      assignRoles: () => Promise.resolve(refused('Эту роль уже удалили')),
      remove: () => Promise.resolve(refused('На это больше нет прав')),
    },
  },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Добавить' }));
    const adding = within(await screen.findByRole('dialog', { name: 'Добавить участника' }));
    await userEvent.click(adding.getByRole('button', { name: /Вереск/ }));
    await waitFor(() => expect(adding.getByRole('alert')).toHaveTextContent('Этот пользователь уже участвует'));
    await userEvent.keyboard('{Escape}');

    await userEvent.click(canvas.getByRole('button', { name: 'Изменить: Очень длинный никнейм 24' }));
    const card = within(await screen.findByRole('dialog', { name: 'Очень длинный никнейм 24' }));
    await userEvent.click(card.getByRole('checkbox', { name: 'Организатор' }));
    await userEvent.click(await card.findByRole('button', { name: 'Сохранить' }));

    // The card stays with the changes of the user
    await waitFor(() => expect(card.getByRole('alert')).toHaveTextContent('Эту роль уже удалили'));
    await expect(card.getByRole('checkbox', { name: 'Организатор' })).toBeChecked();
  },
};

export const NobodyFound: Story = {
  name: 'Никого не нашлось',
  args: { users: all<FoundUser>([]) },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Добавить' }));

    await waitFor(() => expect(screen.getByText('Никого не нашлось')).toBeVisible());
  },
};
