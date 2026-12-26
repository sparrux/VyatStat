import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, userEvent, within } from 'storybook/test';

import { Slider } from './slider';

const meta: Meta<Slider> = {
  title: 'Основные элементы/Ползунок',
  component: Slider,
  render: () => ({
    template: `<input vyatSlider type="range" min="0" max="10" value="4" aria-label="Масштаб" />`,
  }),
};

export default meta;

type Story = StoryObj<Slider>;

export const Default: Story = {
  name: 'Обычный',
  play: async ({ canvasElement }) => {
    const slider = within(canvasElement).getByRole('slider', { name: 'Масштаб' });
    await userEvent.click(slider);
    await expect(slider).toHaveFocus();
  },
};
