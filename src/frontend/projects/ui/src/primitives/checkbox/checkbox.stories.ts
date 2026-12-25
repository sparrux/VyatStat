import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, fn } from 'storybook/test';

import { Checkbox } from './checkbox';

const meta: Meta<Checkbox> = {
  title: 'Основные элементы/Чекбокс',
  component: Checkbox,
  args: { checked: false, disabled: false, checkedChange: fn() },
  render: (args) => ({
    props: args,
    template: `<vyat-checkbox [checked]="checked" [disabled]="disabled" [description]="description" (checkedChange)="checkedChange($event)">Рассматривать заявки</vyat-checkbox>`,
  }),
};

export default meta;

type Story = StoryObj<Checkbox>;

export const Default: Story = { name: 'Не отмечен' };

export const Toggling: Story = {
  name: 'Нажатие на текст',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByText('Рассматривать заявки'));

    await expect(canvas.getByRole('checkbox')).toBeChecked();
    await expect(args.checkedChange).toHaveBeenCalledWith(true);
  },
};

export const Checked: Story = { name: 'Отмечен', args: { checked: true } };

export const Description: Story = {
  name: 'С пояснением',
  args: { checked: true, description: 'Подтверждать и отклонять заявки на участие' },
};

export const Disabled: Story = { name: 'Недоступен', args: { checked: true, disabled: true } };
