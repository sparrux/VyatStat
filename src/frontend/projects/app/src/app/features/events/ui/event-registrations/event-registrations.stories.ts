import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, fn, waitFor } from 'storybook/test';

import { LoadedList } from '../../domain/loaded-list';
import { PendingRegistration, ResolvedRegistration } from '../../domain/registrations';
import { EventRegistrations } from './event-registrations';

const at = (day: number, hour: number) => new Date(2027, 0, day, hour).getTime();
const all = <T>(items: readonly T[]): LoadedList<T> => ({ items, total: items.length });

const pending: readonly PendingRegistration[] = [
  { id: 'fox', nickname: 'Лиса', createdAt: at(11, 9) },
  { id: 'long', nickname: 'Очень длинный никнейм 24', createdAt: at(12, 18) },
];
const history: readonly ResolvedRegistration[] = [
  { id: 'falcon', nickname: 'Сокол', resolvedAt: at(12, 9), outcome: { status: 'approved' } },
  { id: 'mint', nickname: 'Мята', resolvedAt: at(11, 9), outcome: { status: 'cancelled' } },
  { id: 'wave', nickname: 'Волна', resolvedAt: at(10, 9), outcome: { status: 'rejected', reason: 'eventStarted' } },
];

const meta: Meta<EventRegistrations> = {
  title: 'Мероприятия/Заявки',
  component: EventRegistrations,
  args: {
    pending: all(pending),
    history: all(history),
    now: at(13, 12),
    decide: fn(() => Promise.resolve({ done: true, failure: null })),
    morePending: fn(),
    moreHistory: fn(),
  },
  // As wide as in the menu "⋯"
  render: (args) => ({
    props: args,
    template: `
      <div style="width: 17.5rem">
        <app-event-registrations
          [pending]="pending" [history]="history" [now]="now" [decide]="decide"
          (morePending)="morePending()" (moreHistory)="moreHistory()"
        />
      </div>`,
  }),
};

export default meta;

type Story = StoryObj<EventRegistrations>;

export const Pending: Story = {
  name: 'Ждут решения',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Подтвердить: Лиса' }));
    await expect(args.decide).toHaveBeenLastCalledWith(pending[0], 'approve');

    await userEvent.click(canvas.getByRole('button', { name: 'Отклонить: Очень длинный никнейм 24' }));
    await expect(args.decide).toHaveBeenLastCalledWith(pending[1], 'reject');
  },
};

export const History: Story = {
  name: 'История',
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('tab', { name: 'История' }));

    await expect(canvas.getByText('Отклонена: мероприятие началось, 10 января, 09:00')).toBeVisible();
  },
};

export const NothingWaits: Story = {
  name: 'Новых заявок нет',
  args: { pending: all<PendingRegistration>([]) },
  play: async ({ canvas, userEvent }) => {
    // The history opens at once
    await expect(canvas.getByText(/Подтверждена/)).toBeVisible();

    await userEvent.click(canvas.getByRole('tab', { name: 'Ждут решения' }));
    await expect(canvas.getByText('Новых заявок нет')).toBeVisible();
  },
};

export const Refused: Story = {
  name: 'Сервер отказал',
  args: { decide: () => Promise.resolve({ done: false, failure: 'Заявку уже рассмотрели или отозвали' }) },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Подтвердить: Лиса' }));

    await waitFor(() => expect(canvas.getByRole('alert')).toHaveTextContent('Заявку уже рассмотрели'));
  },
};

export const Loading: Story = {
  name: 'Загрузка',
  args: { pending: null, history: null },
};
