import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';
import { expect } from 'storybook/test';

import { TextInput } from '../text-input/text-input';
import { Field } from './field';

const meta: Meta<Field> = {
  title: 'Основные элементы/Поле',
  component: Field,
  decorators: [moduleMetadata({ imports: [TextInput] })],
  args: { label: 'Название' },
  render: (args) => ({
    props: args,
    template: `
      <vyat-field style="max-width: 22rem" [label]="label" [hint]="hint" [error]="error" [disabledReason]="disabledReason">
        <input vyatInput value="Ориентирование" [disabled]="!!disabledReason" />
      </vyat-field>`,
  }),
};

export default meta;

type Story = StoryObj<Field>;

export const Default: Story = { name: 'Обычное' };

export const Hint: Story = {
  name: 'С подсказкой',
  args: { hint: 'Его увидят все участники' },
  play: async ({ canvas }) => {
    await expect(canvas.getByLabelText('Название')).toHaveAccessibleDescription('Его увидят все участники');
  },
};

export const ErrorState: Story = {
  name: 'С ошибкой',
  args: { error: 'Мероприятие с таким названием уже есть', hint: 'Его увидят все участники' },
  play: async ({ canvas }) => {
    const input = canvas.getByLabelText('Название');

    await expect(input).toBeInvalid();
    await expect(input).toHaveAccessibleDescription('Мероприятие с таким названием уже есть');
  },
};

export const Disabled: Story = {
  name: 'Нельзя изменить',
  args: { disabledReason: 'Название нельзя менять, пока мероприятие идёт' },
};

export const Multiline: Story = {
  name: 'Несколько строк',
  render: () => ({
    template: `
      <vyat-field label="Описание" style="max-width: 32rem">
        <textarea vyatInput placeholder="Что будет, что взять с собой, где встречаемся"></textarea>
      </vyat-field>`,
  }),
};

export const DateAndTime: Story = {
  name: 'Дата и время',
  render: () => ({
    template: `
      <div style="display: grid; gap: var(--space-4); max-width: 22rem">
        <vyat-field label="Начало"><input vyatInput type="datetime-local" value="2027-01-10T12:00" /></vyat-field>
        <vyat-field label="Завершение" error="Завершение раньше начала"><input vyatInput type="datetime-local" value="2027-01-09T16:00" /></vyat-field>
      </div>`,
  }),
};
