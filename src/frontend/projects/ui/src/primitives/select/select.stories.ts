import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';
import { expect, fn, screen, waitFor } from 'storybook/test';

import { Field } from '../field/field';
import { Select } from './select';

const meta: Meta<Select<string>> = {
  title: 'Основные элементы/Выпадающий список',
  component: Select,
  decorators: [moduleMetadata({ imports: [Field] })],
  args: {
    value: undefined,
    disabled: false,
    searchable: false,
    options: [
      { value: 'manual', label: 'Вручную' },
      { value: 'auto', label: 'Автоматически' },
      { value: 'closed', label: 'Не принимать' },
    ],
    valueChange: fn(),
  },
  render: (args) => ({
    props: args,
    template: `
      <vyat-field label="Как одобряются заявки" style="max-width: 22rem" [error]="error">
        <vyat-select [options]="options" [value]="value" [disabled]="disabled" [searchable]="searchable" (valueChange)="valueChange($event)" />
      </vyat-field>`,
  }),
};

export default meta;

type Story = StoryObj<Select<string>>;

export const Empty: Story = { name: 'Не выбрано' };

export const Filled: Story = { name: 'Выбрано', args: { value: 'manual' } };

export const Disabled: Story = { name: 'Недоступен', args: { value: 'manual', disabled: true } };

export const Opened: Story = {
  name: 'Открыт',
  args: { value: 'auto' },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('combobox', { name: 'Как одобряются заявки' }));

    await expect(await screen.findByRole('option', { name: 'Автоматически' })).toHaveAttribute('aria-selected', 'true');
  },
};

export const Keyboard: Story = {
  name: 'Выбор с клавиатуры',
  play: async ({ canvas, userEvent, args }) => {
    const select = canvas.getByRole('combobox');
    select.focus();

    await userEvent.keyboard('{ArrowDown}');
    await screen.findByRole('listbox');
    await userEvent.keyboard('{ArrowDown}{Enter}');

    await expect(args.valueChange).toHaveBeenCalledWith('auto');
    await expect(select).toHaveTextContent('Автоматически');
    await expect(select).toHaveFocus();
    await waitFor(() => expect(screen.queryByRole('listbox')).toBeNull());
  },
};
