import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect } from 'storybook/test';

import { DateRange } from './date-range';

const meta: Meta<DateRange> = {
  title: 'Составные компоненты/Промежуток дат',
  component: DateRange,
  args: { from: '', to: '', label: 'Даты мероприятий' },
};

export default meta;

type Story = StoryObj<DateRange>;

export const Empty: Story = { name: 'Пустой' };

export const Filled: Story = { name: 'Заполнен', args: { from: '2027-01-01', to: '2027-01-31' } };

export const Reversed: Story = {
  name: 'Конец раньше начала',
  args: { from: '2027-01-31', to: '2027-01-01' },
  play: async ({ canvas }) => {
    await expect(canvas.getByLabelText('По')).toHaveAccessibleDescription('Раньше начала промежутка');
  },
};
