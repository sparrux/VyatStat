import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';
import { expect } from 'storybook/test';

import { Field } from '../field/field';
import { PasswordInput } from './password-input';

const meta: Meta<PasswordInput> = {
  title: 'Основные элементы/Пароль',
  component: PasswordInput,
  decorators: [moduleMetadata({ imports: [Field] })],
  args: { value: '', disabled: false, autocomplete: 'current-password' },
  render: (args) => ({
    props: args,
    template: `
      <vyat-field label="Пароль" style="max-width: 22rem">
        <vyat-password-input [(value)]="value" [disabled]="disabled" [autocomplete]="autocomplete" />
      </vyat-field>`,
  }),
};

export default meta;

export const Default: StoryObj<PasswordInput> = {
  name: 'Показать и скрыть',
  play: async ({ canvas, userEvent }) => {
    const input = canvas.getByLabelText('Пароль');
    await userEvent.type(input, 'зимний лес');
    await expect(input).toHaveAttribute('type', 'password');

    await userEvent.click(canvas.getByRole('button', { name: 'Показать пароль' }));

    await expect(input).toHaveAttribute('type', 'text');
    await expect(input).toHaveValue('зимний лес');
    await expect(canvas.getByRole('button', { name: 'Скрыть пароль' })).toBeVisible();
  },
};
