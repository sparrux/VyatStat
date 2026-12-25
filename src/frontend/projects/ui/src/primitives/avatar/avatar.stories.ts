import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, waitFor } from 'storybook/test';

import { Avatar } from './avatar';

const picture = `data:image/svg+xml,${encodeURIComponent(
  '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 40 40"><rect width="40" height="40" fill="#7d8794"/><path d="M0 34 14 14l9 12 6-7 11 15v6H0z" fill="#dfe3e8"/></svg>',
)}`;

const meta: Meta<Avatar> = {
  title: 'Основные элементы/Аватар',
  component: Avatar,
  args: { name: 'Север', size: 'medium' },
  argTypes: { size: { control: 'radio', options: ['small', 'medium', 'large'] } },
};

export default meta;

type Story = StoryObj<Avatar>;

export const Letter: Story = { name: 'Буква' };

export const Picture: Story = { name: 'Фото', args: { src: picture } };

export const BrokenPicture: Story = {
  name: 'Фото не загрузилось',
  args: { src: 'data:image/png;base64,broken' },
  play: async ({ canvasElement }) => {
    await waitFor(() => expect(canvasElement.querySelector('img')).toBeNull());
    await expect(canvasElement).toHaveTextContent('С');
  },
};

export const Sizes: Story = {
  name: 'Размеры',
  render: () => ({
    template: `
      <div style="display: flex; align-items: center; gap: var(--space-4)">
        <vyat-avatar name="Север" size="small" /><vyat-avatar name="Лиса" /><vyat-avatar name="Тихий" size="large" />
      </div>`,
  }),
};
