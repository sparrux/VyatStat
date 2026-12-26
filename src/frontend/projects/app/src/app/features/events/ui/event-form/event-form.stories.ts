import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, fn, waitFor } from 'storybook/test';

import { EventValues, newEventValues } from '../../domain/event-values';
import { browserTimeZone } from '../../domain/zoned-time';
import { EventForm } from './event-form';

const at = (day: number, hour: number) => new Date(2027, 0, day, hour).getTime();
const empty = newEventValues({ from: at(18, 10), to: at(18, 18) });
const filled: EventValues = {
  ...empty,
  name: 'Зимний поход',
  description: 'Двухдневный маршрут на лыжах.',
};

const meta: Meta<EventForm> = {
  title: 'Мероприятия/Форма',
  component: EventForm,
  args: {
    ...{
      values: empty,
      status: null,
      now: at(13, 12),
      save: fn(() => Promise.resolve({ status: 'saved', id: 'hike' } as const)),
    },
    ...{ saved: fn(), closed: fn() },
  },
};

export default meta;

type Story = StoryObj<EventForm>;

export const New: Story = {
  name: 'Новое мероприятие',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Сохранить' }));
    await expect(canvas.getByLabelText('Название')).toHaveAccessibleDescription('Введите название');
    await expect(canvas.getByLabelText('Название')).toHaveFocus();
    await expect(args.save).not.toHaveBeenCalled();

    await userEvent.type(canvas.getByLabelText('Название'), 'Зимний поход');
    await userEvent.click(canvas.getByRole('radio', { name: 'Только участники' }));
    await userEvent.click(canvas.getByRole('button', { name: 'Сохранить' }));

    await expect(args.save).toHaveBeenCalledWith({ ...empty, name: 'Зимний поход', privacy: 'private' });
    await waitFor(() => expect(args.saved).toHaveBeenCalledWith('hike'));
  },
};

export const OtherTimeZone: Story = {
  name: 'Другой часовой пояс',
  args: { values: { ...filled, timeZone: 'Asia/Kathmandu' }, status: 'published' },
  play: async ({ canvas }) => {
    await expect(canvas.getByLabelText('Начало')).toHaveAccessibleDescription(/^У вас/);
  },
};

export const Ongoing: Story = {
  name: 'Мероприятие идёт',
  args: { values: filled, status: 'ongoing', now: at(18, 12) },
  play: async ({ canvas }) => {
    await expect(canvas.getByLabelText('Название')).toBeDisabled();
    await expect(canvas.getByLabelText('Начало')).toHaveAccessibleDescription('Мероприятие уже идёт');
    await expect(canvas.getByRole('radio', { name: 'Все' })).toBeDisabled();
    await expect(canvas.getByLabelText('Описание')).toBeEnabled();
  },
};

export const WrongDates: Story = {
  name: 'Ошибка в датах',
  args: { values: { ...filled, timeZone: browserTimeZone(), endsAt: filled.startsAt } },
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Сохранить' }));

    await expect(canvas.getByLabelText('Завершение')).toHaveAccessibleDescription('Должно быть позже начала');
    await expect(args.save).not.toHaveBeenCalled();
  },
};

export const Refused: Story = {
  name: 'Сервер отказал',
  args: {
    values: filled,
    save: fn(() => Promise.resolve({ status: 'refused', fields: {}, text: 'На это больше нет прав' } as const)),
  },
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Сохранить' }));
    await waitFor(() => expect(canvas.getByRole('alert')).toHaveTextContent('На это больше нет прав'));

    // The form can be sent again as it is
    await userEvent.click(canvas.getByRole('button', { name: 'Сохранить' }));
    await waitFor(() => expect(args.save).toHaveBeenCalledTimes(2));
    await expect(args.saved).not.toHaveBeenCalled();
  },
};

export const RefusedField: Story = {
  name: 'Сервер отказал из-за поля',
  args: {
    values: filled,
    save: fn(() =>
      Promise.resolve({
        ...{ status: 'refused', text: null },
        fields: { timeZone: 'Сервер не знает этот часовой пояс' },
      } as const),
    ),
  },
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Сохранить' }));
    await waitFor(() => expect(canvas.getByText('Сервер не знает этот часовой пояс')).toBeVisible());
    await expect(canvas.getByRole('alert')).toBeEmptyDOMElement();
    await expect(args.saved).not.toHaveBeenCalled();
  },
};

export const PastDraft: Story = {
  name: 'Черновик в прошлом',
  args: { values: filled, status: 'draft', now: at(25, 12) },
};
