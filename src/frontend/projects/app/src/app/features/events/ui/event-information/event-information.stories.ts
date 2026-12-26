import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, fn, screen } from 'storybook/test';

import { EventAccess, EventDetails } from '../../domain/event-details';
import { allPermissions, noPermissions } from '../../domain/roles';
import { browserTimeZone } from '../../domain/zoned-time';
import { EventInformation } from './event-information';

const at = (day: number, hour: number) => new Date(2027, 0, day, hour).getTime();
const NOW = at(13, 12);

const guest: EventAccess = { ...noPermissions, isCreator: false };
const creator: EventAccess = { ...allPermissions, isCreator: true };

const event = (changes: Partial<EventDetails> = {}): EventDetails => ({
  id: 'hike',
  name: 'Зимний поход',
  description: '',
  startsAt: at(18, 9),
  endsAt: at(20, 18),
  timeZone: browserTimeZone(),
  status: 'published',
  isPrivate: false,
  participates: false,
  registrationIsOpen: true,
  registrationPolicy: 'manual',
  creator: 'Лиса',
  access: guest,
  ownRegistration: null,
  ...changes,
});

const meta: Meta<EventInformation> = {
  title: 'Мероприятия/Информация',
  component: EventInformation,
  args: { event: event(), now: NOW, busy: null, failure: null, chosen: fn() },
};

export default meta;

type Story = StoryObj<EventInformation>;

export const Guest: Story = {
  name: 'Гость, регистрация открыта',
  play: async ({ canvas, userEvent, args }) => {
    await expect(canvas.getByText('Начнётся через 5 дней')).toBeVisible();
    await expect(canvas.queryByRole('button', { name: 'Действия мероприятия' })).toBeNull();

    await userEvent.click(canvas.getByRole('button', { name: 'Участвовать' }));

    await expect(args.chosen).toHaveBeenCalledWith('apply');
  },
};

export const RegistrationClosed: Story = {
  name: 'Гость, регистрация закрыта',
  args: { event: event({ registrationIsOpen: false }) },
  play: async ({ canvas }) => {
    await expect(canvas.getAllByText('Регистрация закрыта')).toHaveLength(1);
  },
};

export const Waiting: Story = {
  name: 'Заявка ждёт решения',
  args: { event: event({ ownRegistration: { id: 'own', status: 'pending' } }) },
};

export const Rejected: Story = {
  name: 'Заявка отклонена',
  args: { event: event({ ownRegistration: { id: 'own', status: 'rejected', reason: 'byOrganizer' } }) },
};

export const Participant: Story = {
  name: 'Участник, другой часовой пояс',
  // Differs from the time zone of any browser that runs the stories
  args: { event: event({ participates: true, isPrivate: true, timeZone: 'Asia/Kathmandu' }) },
  play: async ({ canvas }) => {
    await expect(canvas.getByText(/На месте: .*UTC\+5:45/)).toBeVisible();
    await expect(canvas.getByText('Вы участвуете')).toBeVisible();
  },
};

export const Creator: Story = {
  name: 'Создатель, черновик',
  args: { event: event({ status: 'draft', participates: true, registrationIsOpen: false, access: creator }) },
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Действия мероприятия' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Редактировать' }));

    await expect(args.chosen).toHaveBeenCalledWith('edit');
  },
};

export const Requests: Story = {
  name: 'Ждут заявки',
  args: { event: event({ participates: true, access: creator }), waiting: 3 },
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Действия мероприятия. Заявки: 3' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Заявки 3' }));

    // A section, not an action of the page
    await expect(args.chosen).not.toHaveBeenCalled();
  },
};

export const Failure: Story = {
  name: 'Действие не выполнено',
  args: { ...Creator.args, failure: 'Опубликовать нельзя: дата начала уже прошла. Измените её в форме' },
};

export const Busy: Story = {
  name: 'Действие выполняется',
  args: { ...Creator.args, busy: 'publish' },
};

export const Cancelled: Story = {
  name: 'Отменено',
  args: { event: event({ status: 'cancelled', participates: true, registrationIsOpen: false }) },
};
