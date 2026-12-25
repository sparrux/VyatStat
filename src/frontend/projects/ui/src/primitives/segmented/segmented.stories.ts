import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, fn } from 'storybook/test';

import { Segmented } from './segmented';

const meta: Meta<Segmented<string>> = {
  title: 'Основные элементы/Переключатель',
  component: Segmented,
  args: {
    label: 'Какие мероприятия показать',
    value: 'all',
    disabled: false,
    options: [
      { value: 'all', label: 'Все' },
      { value: 'mine', label: 'Мои' },
      { value: 'applications', label: 'Мои заявки' },
    ],
    valueChange: fn(),
  },
};

export default meta;

type Story = StoryObj<Segmented<string>>;

export const Default: Story = { name: 'Обычный' };

export const Switching: Story = {
  name: 'Переключение',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByText('Мои'));

    await expect(canvas.getByRole('radio', { name: 'Мои' })).toBeChecked();
    await expect(args.valueChange).toHaveBeenCalledWith('mine');
  },
};

export const Disabled: Story = { name: 'Недоступен', args: { disabled: true } };
