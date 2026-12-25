import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';
import { expect, fn } from 'storybook/test';

import { Icon } from '../icon/icon';
import { Button } from './button';

type Args = Button & { text: string; clicked: () => void };

const meta: Meta<Args> = {
  title: 'Основные элементы/Кнопка',
  component: Button,
  decorators: [moduleMetadata({ imports: [Icon] })],
  args: { text: 'Участвовать', variant: 'default', size: 'medium', round: false, loading: false, clicked: fn() },
  argTypes: { variant: { control: 'radio', options: ['main', 'default', 'quiet'] } },
  render: (args) => ({
    props: args,
    template: `<button vyatButton type="button" [variant]="variant" [size]="size" [loading]="loading" (click)="clicked()">{{ text }}</button>`,
  }),
};

export default meta;

type Story = StoryObj<Args>;

export const Main: Story = {
  name: 'Главная',
  args: { variant: 'main' },
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Участвовать' }));

    await expect(args.clicked).toHaveBeenCalledOnce();
  },
};

export const Default: Story = { name: 'Обычная' };

export const Quiet: Story = { name: 'Тихая', args: { variant: 'quiet', text: 'Отозвать' } };

export const Small: Story = { name: 'Маленькая', args: { size: 'small', text: 'Подтвердить' } };

export const Loading: Story = {
  name: 'Загрузка',
  args: { variant: 'main', loading: true },
  play: async ({ canvas, userEvent, args }) => {
    const button = canvas.getByRole('button', { name: 'Участвовать' });

    await userEvent.click(button);

    await expect(args.clicked).not.toHaveBeenCalled();
    await expect(button).toHaveAttribute('aria-busy', 'true');
  },
};

export const Disabled: Story = {
  name: 'Недоступная',
  render: () => ({
    template: `
      <div style="display: flex; flex-wrap: wrap; gap: var(--space-4)">
        <button vyatButton type="button" variant="main" disabled>Главная</button>
        <button vyatButton type="button" disabled>Обычная</button>
        <button vyatButton type="button" variant="quiet" disabled>Тихая</button>
      </div>`,
  }),
};

export const WithIcon: Story = {
  name: 'С иконкой',
  render: () => ({
    template: `
      <div style="display: flex; flex-wrap: wrap; align-items: center; gap: var(--space-4)">
        <button vyatButton type="button">Создать <vyat-icon name="plus" /></button>
        <button vyatButton type="button" round aria-label="Действия с мероприятием"><vyat-icon name="more" /></button>
        <button vyatButton type="button" round size="small" aria-label="Добавить участника"><vyat-icon name="plus" /></button>
        <button vyatButton type="button" round size="small" variant="quiet" aria-label="Изменить"><vyat-icon name="edit" /></button>
      </div>`,
  }),
};

export const Link: Story = {
  name: 'Ссылка',
  render: () => ({ template: `<a vyatButton href="#">Ко всем мероприятиям</a>` }),
};

/** Proves that the preview has loaded the tokens: without them every story would still render. */
export const Styles: Story = {
  name: 'Стили подключены',
  args: { variant: 'main' },
  globals: { theme: 'light' },
  play: async ({ canvas }) => {
    await expect(getComputedStyle(canvas.getByRole('button')).backgroundColor).toBe('oklch(0.36 0.02 260)');
  },
};
