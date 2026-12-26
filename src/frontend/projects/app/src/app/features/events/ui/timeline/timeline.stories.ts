import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, fn, userEvent, waitFor, within } from 'storybook/test';

import { EventItem } from '../../domain/event-item';
import { FormEvent } from '../../domain/timeline/event-dates';
import { Timeline } from './timeline';

const at = (day: number, hour = 0) => new Date(2027, 0, day, hour).getTime();
const NOW = at(13, 12);

const event = (id: string, name: string, startsAt: number, endsAt: number, changes: Partial<EventItem> = {}) => ({
  ...{ id, name, startsAt, endsAt, status: 'published' as const, isPrivate: false, participates: false },
  ...changes,
});

const camp = event('camp', 'Лесной лагерь', at(12, 9), at(16, 18), { status: 'ongoing', participates: true });
const hike = event('hike', 'Зимний поход', at(20, 9), at(26, 18), { participates: true, isPrivate: true });
const events = [
  event('skiing', 'Лыжная подготовка', at(2, 10), at(7, 18), { status: 'completed' }),
  camp,
  hike,
  event('climbing', 'Ледолазание', at(28, 9), at(32, 18), { status: 'cancelled' }),
];
const form: FormEvent = { eventId: null, name: 'Новое мероприятие', startsAt: at(20, 10), endsAt: at(24, 18) };

const meta: Meta<Timeline> = {
  title: 'Мероприятия/Таймлайн',
  component: Timeline,
  args: {
    ...{ events, now: NOW, selected: null, found: null, form: null, loading: false, neighbours: null },
    ...{ eventSelect: fn(), create: fn(), rangeChange: fn(), formChange: fn() },
  },
  render: (args) => ({
    props: args,
    template: `
      <app-timeline style="max-inline-size: 62rem"
        [events]="events" [now]="now" [selected]="selected" [found]="found" [loading]="loading" [neighbours]="neighbours"
        [(form)]="form" (formChange)="formChange($event)" (eventSelect)="eventSelect($event)"
        (create)="create($event)" (rangeChange)="rangeChange($event)" />`,
  }),
};

export default meta;

type Story = StoryObj<Timeline>;

// Gestures. The mouse always has the pointer 1, only a real pointer can be captured.

const find = (root: HTMLElement, selector: string) => {
  const found = root.querySelector<HTMLElement>(selector);
  if (!found) {
    throw new Error(`There is no ${selector}`);
  }
  return found;
};
const centerOf = (element: HTMLElement) => {
  const { left, top, width, height } = element.getBoundingClientRect();
  return { x: left + width / 2, y: top + height / 2 };
};
const point = (target: HTMLElement, type: string, x: number, y: number, pointerId = 1) => {
  target.dispatchEvent(
    new PointerEvent(type, { bubbles: true, cancelable: true, pointerId, button: 0, clientX: x, clientY: y }),
  );
};
/** Ends with a click on the same element, as a browser does. */
const drag = (target: HTMLElement, dx: number, dy = 0) => {
  const { x, y } = centerOf(target);
  point(target, 'pointerdown', x, y);
  point(target, 'pointermove', x + dx / 2, y + dy / 2);
  point(target, 'pointermove', x + dx, y + dy);
  point(target, 'pointerup', x + dx, y + dy);
  target.click();
};
const ready = (root: HTMLElement) => waitFor(() => expect(root.querySelector('.line')).not.toBeNull());
const dayWidth = (root: HTMLElement) => find(root, '.area').clientWidth / 45;
const period = (root: HTMLElement) => find(root, '.period').textContent;

export const Statuses: Story = {
  name: 'Статусы',
  args: { selected: camp },
  play: async ({ canvas, args }) => {
    await userEvent.click(await canvas.findByRole('button', { name: /Зимний поход.*Вы участвуете, Закрытое/ }));

    await expect(args.eventSelect).toHaveBeenCalledWith(hike);
    await expect(canvas.getByRole('button', { name: /Лесной лагерь/ })).toHaveAttribute('aria-current', 'true');
  },
};

export const Found: Story = {
  name: 'Найденное поиском',
  args: { selected: camp, found: new Set(['hike']) },
  play: async ({ canvas }) => {
    await expect(await canvas.findByRole('button', { name: /Зимний поход.*Найдено/ })).not.toHaveClass('faded');
    await expect(canvas.getByRole('button', { name: /Лыжная подготовка/ })).toHaveClass('faded');
    await expect(canvas.getByRole('button', { name: /Ледолазание/ })).toHaveClass('faded');
    // The open event stays bright, but it is not called found
    const open = canvas.getByRole('button', { name: /Лесной лагерь/ });
    await expect(open).not.toHaveClass('faded');
    await expect(open).not.toHaveAccessibleName(/Найдено/);
  },
};

export const Phone: Story = {
  name: 'Узкий экран',
  args: { selected: camp },
  decorators: [
    (story) => ({ ...story(), template: `<div style="inline-size: 20rem">${story().template ?? ''}</div>` }),
  ],
};

export const Panning: Story = {
  name: 'Прокрутка',
  play: async ({ canvas, canvasElement, args }) => {
    const bar = await canvas.findByRole('button', { name: /Лесной лагерь/ });
    const before = bar.getBoundingClientRect().left;

    drag(bar, 120);

    await waitFor(() => expect(bar.getBoundingClientRect().left).toBeGreaterThan(before + 100));
    await expect(args.eventSelect).not.toHaveBeenCalled();
    await expect(find(canvasElement, '.area').scrollLeft).toBe(0);
  },
};

export const Interval: Story = {
  name: 'Выделение промежутка',
  play: async ({ canvasElement, args }) => {
    await ready(canvasElement);
    const strip = find(canvasElement, '.strip');
    const { left, top } = strip.getBoundingClientRect();
    // The first scale starts 18 days before the current moment: at noon of December 26
    const xOf = (day: number) => left + (day + 4.5) * dayWidth(canvasElement);

    point(strip, 'pointerdown', xOf(20.5), top + 10);
    point(strip, 'pointermove', xOf(18.5), top + 10);
    await waitFor(() => expect(find(canvasElement, '.selection')).toHaveTextContent('18 января – 20 января'));
    point(strip, 'pointerup', xOf(18.5), top + 10);

    await expect(args.create).toHaveBeenCalledWith({ from: at(18, 10), to: at(20, 18) });
    await waitFor(() => expect(canvasElement.querySelector('.selection')).toBeNull());
  },
};

export const CancelledInterval: Story = {
  name: 'Выделение отменено',
  play: async ({ canvasElement, args }) => {
    await ready(canvasElement);
    const strip = find(canvasElement, '.strip');
    const { x, y } = centerOf(strip);
    point(strip, 'pointerdown', x, y);
    point(strip, 'pointermove', x + 100, y);

    await userEvent.keyboard('{Escape}');
    point(strip, 'pointerup', x + 100, y);

    await expect(args.create).not.toHaveBeenCalled();
    await waitFor(() => expect(canvasElement.querySelector('.selection')).toBeNull());
  },
};

export const FormBar: Story = {
  name: 'Открытая форма',
  args: { form },
  play: async ({ canvasElement, args }) => {
    await ready(canvasElement);
    const day = dayWidth(canvasElement);

    drag(find(canvasElement, '[data-bar-part=whole]'), 2 * day);
    await expect(args.formChange).toHaveBeenLastCalledWith({ ...form, startsAt: at(22, 10), endsAt: at(26, 18) });

    await waitFor(() => expect(find(canvasElement, '[data-bar-part=end]')).toBeVisible());
    drag(find(canvasElement, '[data-bar-part=end]'), -day);
    await expect(args.formChange).toHaveBeenLastCalledWith({ ...form, startsAt: at(22, 10), endsAt: at(25, 18) });

    drag(find(canvasElement, '[data-bar-part=start]'), day);
    await expect(args.formChange).toHaveBeenLastCalledWith({ ...form, startsAt: at(23, 10), endsAt: at(25, 18) });
  },
};

export const EditedEvent: Story = {
  name: 'Мероприятие в форме',
  args: { selected: hike, form: { eventId: 'hike', name: hike.name, startsAt: hike.startsAt, endsAt: hike.endsAt } },
  play: async ({ canvas, canvasElement }) => {
    await canvas.findByRole('button', { name: /Лесной лагерь/ });

    // Only its bar with the edges, not the event itself
    await expect(canvas.queryByRole('button', { name: /Зимний поход/ })).toBeNull();
    await expect(find(canvasElement, '[data-bar-part=whole]')).toHaveTextContent('Зимний поход');
  },
};

export const LockedDates: Story = {
  name: 'Даты нельзя изменить',
  args: {
    selected: camp,
    form: { eventId: 'camp', name: camp.name, startsAt: camp.startsAt, endsAt: camp.endsAt, locked: true },
  },
  play: async ({ canvasElement, args }) => {
    const bar = await waitFor(() => find(canvasElement, '.block.draft'));

    await expect(canvasElement.querySelector('[data-bar-part]')).toBeNull();
    drag(bar, 2 * dayWidth(canvasElement));

    await expect(args.formChange).not.toHaveBeenCalled();
  },
};

export const Draft: Story = {
  name: 'Открытый черновик',
  args: { selected: event('draft', 'Весенний лагерь', at(18, 9), at(24, 18), { status: 'draft' }) },
};

export const Scale: Story = {
  name: 'Масштаб',
  play: async ({ canvas, canvasElement }) => {
    await ready(canvasElement);
    const slider = canvas.getByRole('slider', { name: 'Масштаб' });
    await expect(slider).toHaveAttribute('aria-valuetext', 'Видно 45 дней');

    await userEvent.click(canvas.getByRole('button', { name: 'Отдалить' }));
    await waitFor(() => expect(slider).toHaveAttribute('aria-valuetext', 'Видно 82 дня'));

    await userEvent.click(canvas.getByRole('button', { name: 'Приблизить' }));
    await userEvent.click(canvas.getByRole('button', { name: 'Приблизить' }));
    await waitFor(() => expect(slider).toHaveAttribute('aria-valuetext', 'Видно 25 дней'));
  },
};

export const Wheel: Story = {
  name: 'Масштаб колесом',
  play: async ({ canvas, canvasElement }) => {
    const bar = await canvas.findByRole('button', { name: /Лесной лагерь/ });
    const { left, top, width } = bar.getBoundingClientRect();
    const wheel = () =>
      bar.dispatchEvent(
        new WheelEvent('wheel', { bubbles: true, cancelable: true, deltaY: -200, clientX: left, clientY: top }),
      );

    // The page must not scroll
    await expect(wheel()).toBe(false);

    await waitFor(() => expect(bar.getBoundingClientRect().width).toBeGreaterThan(width * 1.5));
    // The moment under the pointer stays in its place
    await expect(Math.abs(bar.getBoundingClientRect().left - left)).toBeLessThan(2);
    await expect(period(canvasElement)).not.toBe('');
  },
};

export const Pinch: Story = {
  name: 'Масштаб щипком',
  play: async ({ canvas, canvasElement, args }) => {
    const bar = await canvas.findByRole('button', { name: /Лесной лагерь/ });
    const { width } = bar.getBoundingClientRect();
    const rows = find(canvasElement, '.rows');
    const { x, y } = centerOf(bar);

    point(rows, 'pointerdown', x - 40, y, 11);
    point(rows, 'pointerdown', x + 40, y, 12);
    point(rows, 'pointermove', x - 80, y, 11);
    point(rows, 'pointermove', x + 80, y, 12);

    await waitFor(() => expect(bar.getBoundingClientRect().width).toBeCloseTo(width * 2, 0));
    await expect(centerOf(bar).x).toBeCloseTo(x, 0);

    point(rows, 'pointerup', x - 80, y, 11);
    point(rows, 'pointerup', x + 80, y, 12);
    await expect(args.eventSelect).not.toHaveBeenCalled();
  },
};

export const Keyboard: Story = {
  name: 'Клавиатура',
  play: async ({ canvas, canvasElement }) => {
    const bar = await canvas.findByRole('button', { name: /Лесной лагерь/ });
    const { left } = bar.getBoundingClientRect();
    find(canvasElement, '.area').focus();

    await userEvent.keyboard('{ArrowRight}');
    await waitFor(() => expect(bar.getBoundingClientRect().left).toBeLessThan(left - 5 * dayWidth(canvasElement)));

    await userEvent.keyboard('{Home}');
    await waitFor(() =>
      expect(Math.abs(centerOf(find(canvasElement, '.now')).x - centerOf(find(canvasElement, '.area')).x)).toBeLessThan(
        3,
      ),
    );
  },
};

const trainings = [9, 12, 15, 18].map((hour) =>
  event(`training-${String(hour)}`, `Тренировка в ${String(hour)}`, at(14, hour), at(14, hour + 2)),
);

export const Group: Story = {
  name: 'Группа',
  args: { events: trainings },
  play: async ({ canvas }) => {
    await userEvent.click(await canvas.findByRole('button', { name: 'Мероприятий рядом: 4' }));

    await waitFor(() => expect(canvas.getAllByRole('button', { name: /Тренировка в/ })).toHaveLength(4), {
      timeout: 3000,
    });
    await expect(canvas.queryByRole('button', { name: /Мероприятий рядом/ })).toBeNull();
  },
};

export const InseparableGroup: Story = {
  name: 'Группа, которая не распадается',
  args: {
    events: [
      event('first', 'Сбор', at(14, 9), at(14, 9) + 600_000),
      event('second', 'Построение', at(14, 9) + 600_000, at(14, 10)),
    ],
  },
  play: async ({ canvas, args }) => {
    const group = await canvas.findByRole('button', { name: 'Мероприятий рядом: 2' });
    const slider = canvas.getByRole('slider', { name: 'Масштаб' });
    await userEvent.click(group);
    await waitFor(() => expect(slider).toHaveAttribute('aria-valuetext', 'Видно 1 день'));
    await expect(args.eventSelect).not.toHaveBeenCalled();
    // The flight is over
    await new Promise((resolve) => setTimeout(resolve, 700));

    await userEvent.click(await canvas.findByRole('button', { name: 'Мероприятий рядом: 2' }));

    await expect(args.eventSelect).toHaveBeenCalledWith(expect.objectContaining({ id: 'first' }));
  },
};

export const ManyTracks: Story = {
  name: 'Много дорожек',
  args: {
    events: Array.from({ length: 6 }, (_, index) =>
      event(`parallel-${String(index)}`, `Выезд ${String(index + 1)}`, at(12 + index), at(20 + index)),
    ),
  },
  play: async ({ canvas }) => {
    const last = await canvas.findByRole('button', { name: /Выезд 6/ });
    const { top } = last.getBoundingClientRect();

    await userEvent.click(canvas.getByRole('button', { name: /Ещё/ }));

    await waitFor(() => expect(last.getBoundingClientRect().top).toBeLessThan(top - 50));
    await waitFor(() => expect(canvas.queryByRole('button', { name: /Ещё/ })).toBeNull());
  },
};

export const Empty: Story = {
  name: 'Пустой промежуток',
  args: { events: [], neighbours: { previous: event('old', 'Старый поход', at(-300), at(-298)), next: null } },
  play: async ({ canvas, canvasElement }) => {
    await userEvent.click(await canvas.findByRole('button', { name: 'Предыдущее' }));

    await expect(canvas.queryByRole('button', { name: 'Следующее' })).toBeNull();
    await waitFor(() => expect(period(canvasElement)).toContain('2026'));
  },
};

export const Loading: Story = {
  name: 'Загрузка',
  args: { events: [], loading: true },
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole('status')).toHaveTextContent('Загрузка');
  },
};
