import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, fireEvent, fn, screen, waitFor } from 'storybook/test';

import { FoundEvent, noConditions } from '../../domain/event-search';
import { EventSearch } from './event-search';

const at = (day: number, hour: number) => new Date(2027, 0, day, hour).getTime();

const event = (id: string, name: string, day: number, changes: Partial<FoundEvent> = {}): FoundEvent => ({
  ...{ id, name, startsAt: at(day, 9), endsAt: at(day + 1, 18), status: 'published', isPrivate: false },
  ...{ participates: false, registrationIsOpen: false, memberCount: 12, ...changes },
});
const items = [
  event('hike', 'Зимний поход', 20, { registrationIsOpen: true }),
  event('orienteering', 'Соревнования по спортивному ориентированию', 17, { status: 'draft', isPrivate: true }),
  event('camp', 'Лесной лагерь', 12, { status: 'ongoing', memberCount: 1 }),
  event('climbing', 'Ледолазание', 5, { status: 'cancelled' }),
  event('skiing', 'Лыжная подготовка', 2, { status: 'completed' }),
];

const meta: Meta<EventSearch> = {
  title: 'Мероприятия/Поиск',
  component: EventSearch,
  args: {
    ...{ events: { items, total: items.length }, now: at(13, 12), selectedId: 'camp' },
    ...{ searched: fn(), more: fn(), chosen: fn() },
  },
  render: (args) => ({
    props: args,
    template: `
      <div style="min-height: 44rem; padding: 1rem">
        <app-event-search
          style="max-width: 18rem; --opened-size: min(28rem, 100vw - 3rem)"
          [events]="events" [now]="now" [selectedId]="selectedId"
          (searched)="searched($event)" (more)="more()" (chosen)="chosen($event)"
        />
        <button type="button" style="float: right">Рядом</button>
      </div>`,
  }),
};

export default meta;

type Story = StoryObj<EventSearch>;
type Canvas = Parameters<NonNullable<Story['play']>>[0]['canvas'];

const field = (canvas: Canvas) => canvas.getByRole('searchbox', { name: 'Поиск' });
const list = (canvas: Canvas) => canvas.queryByRole('list');
const closed = (canvas: Canvas) => waitFor(() => expect(list(canvas)).toBeNull());

export const Closed: Story = {
  name: 'Свёрнут',
  play: async ({ canvas, args }) => {
    await expect(list(canvas)).toBeNull();
    await expect(args.searched).not.toHaveBeenCalled();
  },
};

export const Choosing: Story = {
  name: 'Список и выбор',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(field(canvas));

    await expect(args.searched).toHaveBeenCalledExactlyOnceWith(noConditions);
    await expect(field(canvas)).toHaveFocus();
    await expect(canvas.getByRole('button', { name: /Лесной лагерь/ })).toHaveAttribute('aria-current', 'true');
    const hike = canvas.getByRole('button', { name: /Зимний поход.*Опубликовано.*Регистрация открыта.*Публичное/ });

    await userEvent.click(hike);

    await expect(args.chosen).toHaveBeenCalledExactlyOnceWith(items[0]);
    await closed(canvas);
  },
};

export const Typing: Story = {
  name: 'Ввод текста',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(field(canvas));
    const scroller = list(canvas)?.parentElement;
    scroller?.scrollTo({ top: 50 });
    await expect(scroller?.scrollTop).toBe(50);
    await userEvent.keyboard('поход');

    await waitFor(() => expect(args.searched).toHaveBeenLastCalledWith({ ...noConditions, text: 'поход' }));
    await expect(scroller?.scrollTop).toBe(0);
    // When the list opens and when the user has stopped typing
    await expect(args.searched).toHaveBeenCalledTimes(2);

    // The browser would clear the field
    await userEvent.keyboard('{Escape}');
    await closed(canvas);
    await expect(field(canvas)).toHaveValue('поход');

    await userEvent.keyboard('ы');
    await expect(list(canvas)).not.toBeNull();
  },
};

export const Conditions: Story = {
  name: 'Условия остаются до сброса',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(field(canvas));
    await userEvent.click(canvas.getByRole('radio', { name: 'Мои' }));
    await expect(args.searched).toHaveBeenLastCalledWith({ ...noConditions, involvement: 'member' });

    await userEvent.click(canvas.getByRole('button', { name: 'Рядом' }));
    await closed(canvas);
    await expect(field(canvas)).toHaveAttribute('placeholder', 'Мои');

    await userEvent.click(canvas.getByRole('button', { name: 'Очистить' }));

    await expect(args.searched).toHaveBeenLastCalledWith(noConditions);
    await expect(field(canvas)).toHaveAttribute('placeholder', 'Поиск');
    await expect(list(canvas)).toBeNull();
  },
};

export const Settings: Story = {
  name: 'Сортировка и даты',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(field(canvas));
    await userEvent.click(canvas.getByRole('button', { name: 'Сортировка и даты' }));

    // The list of the select is over the card: neither a click in it nor Escape closes the card
    await userEvent.click(canvas.getByRole('combobox', { name: /Сортировка/ }));
    await screen.findByRole('listbox');
    // The CDK looks at `keyCode`, and `userEvent` does not set it
    await fireEvent.keyDown(canvas.getByRole('combobox', { name: /Сортировка/ }), { key: 'Escape', keyCode: 27 });
    await waitFor(() => expect(screen.queryByRole('listbox')).toBeNull());
    await expect(list(canvas)).not.toBeNull();
    await userEvent.click(canvas.getByRole('combobox', { name: /Сортировка/ }));
    await userEvent.click(await screen.findByRole('option', { name: 'Сначала старые' }));
    await expect(args.searched).toHaveBeenLastCalledWith({ ...noConditions, order: 'oldest' });
    await expect(canvas.getByRole('button', { name: 'Сортировка и даты: изменены' })).toBeVisible();

    await userEvent.type(canvas.getByLabelText('С'), '2027-01-10');
    const conditions = { ...noConditions, order: 'oldest', from: '2027-01-10' };
    await waitFor(() => expect(args.searched).toHaveBeenLastCalledWith(conditions));

    // The end before the start is not looked for
    await userEvent.type(canvas.getByLabelText('По'), '2027-01-05');
    await waitFor(() => expect(canvas.getByText('Раньше начала промежутка')).toBeVisible());
    await new Promise((resolve) => setTimeout(resolve, 400));
    await expect(args.searched).toHaveBeenLastCalledWith(conditions);
  },
};

export const Loading: Story = {
  name: 'Загрузка',
  args: { events: null },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(field(canvas));
  },
};

export const LongList: Story = {
  name: 'Загружена часть списка',
  args: { events: { items: items.slice(0, 2), total: 60 } },
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(field(canvas));

    await waitFor(() => expect(args.more).toHaveBeenCalled());
  },
};

export const NothingFound: Story = {
  name: 'Ничего не нашлось',
  args: { events: { items: [], total: 0 } },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(field(canvas));

    await waitFor(() => expect(canvas.getByText('Ничего не нашлось')).toBeVisible());
  },
};
