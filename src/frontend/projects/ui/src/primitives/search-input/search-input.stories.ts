import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, fn } from 'storybook/test';

import { SearchInput } from './search-input';

const meta: Meta<SearchInput> = {
  title: 'Основные элементы/Поиск',
  component: SearchInput,
  args: { value: '', label: 'Поиск' },
  render: (args) => ({
    props: args,
    template: `<vyat-search-input style="max-width: 19rem" [label]="label" [(value)]="value" />`,
  }),
};

export default meta;

type Story = StoryObj<SearchInput>;

export const Empty: Story = { name: 'Пустой' };

export const Filled: Story = {
  name: 'С запросом',
  args: { value: 'Ориентирование' },
};

export const Clearing: Story = {
  name: 'Очистка',
  args: { value: 'Лыжи' },
  play: async ({ canvas, userEvent }) => {
    const input = canvas.getByRole('searchbox', { name: 'Поиск' });

    await userEvent.click(canvas.getByRole('button', { name: 'Очистить' }));

    await expect(input).toHaveValue('');
    await expect(input).toHaveFocus();
    await expect(canvas.queryByRole('button')).toBeNull();
  },
};

export const Clearable: Story = {
  name: 'Есть что сбросить без текста',
  args: { placeholder: 'Мои', clearable: true, cleared: fn() },
  render: (args) => ({
    props: args,
    template: `
      <vyat-search-input
        style="max-width: 19rem" [placeholder]="placeholder" [clearable]="clearable" (cleared)="cleared()"
      />`,
  }),
  play: async ({ canvas, userEvent, args }) => {
    await expect(canvas.getByRole('searchbox', { name: 'Поиск' })).toHaveAttribute('placeholder', 'Мои');

    await userEvent.click(canvas.getByRole('button', { name: 'Очистить' }));

    await expect(args.cleared).toHaveBeenCalledOnce();
  },
};
