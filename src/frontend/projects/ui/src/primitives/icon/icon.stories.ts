import type { Meta, StoryObj } from '@storybook/angular-vite';

import { Icon } from './icon';
import { icons } from './icons';

const meta: Meta<Icon> = {
  title: 'Основные элементы/Иконка',
  component: Icon,
  args: { name: 'search' },
};

export default meta;

type Story = StoryObj<Icon>;

export const Single: Story = { name: 'Одна' };

export const All: Story = {
  name: 'Все',
  render: () => ({
    props: { names: Object.keys(icons) },
    template: `
      <div style="display: grid; grid-template-columns: repeat(auto-fill, minmax(7rem, 1fr)); gap: var(--space-5)">
        @for (name of names; track name) {
          <div style="display: grid; justify-items: center; gap: var(--space-2); font-size: var(--font-size-caption)">
            <vyat-icon [name]="name" />{{ name }}
          </div>
        }
      </div>`,
  }),
};
