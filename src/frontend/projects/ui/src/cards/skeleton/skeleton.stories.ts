import type { Meta, StoryObj } from '@storybook/angular-vite';

import { Skeleton } from './skeleton';

const meta: Meta<Skeleton> = {
  title: 'Карточки/Заглушка загрузки',
  component: Skeleton,
  args: { shape: 'line' },
  argTypes: { shape: { control: 'radio', options: ['line', 'circle', 'block'] } },
};

export default meta;

type Story = StoryObj<Skeleton>;

export const Single: Story = { name: 'Одна' };

export const List: Story = {
  name: 'Список',
  render: () => ({
    template: `
      <div aria-busy="true" style="display: grid; gap: var(--space-4); max-width: 22rem">
        @for (width of [70, 50, 60]; track width) {
          <div style="display: flex; align-items: center; gap: var(--space-3)">
            <vyat-skeleton shape="circle" />
            <div style="display: grid; flex: 1; gap: var(--space-2)">
              <vyat-skeleton [style.width.%]="width" /><vyat-skeleton style="width: 35%" />
            </div>
          </div>
        }
      </div>`,
  }),
};
