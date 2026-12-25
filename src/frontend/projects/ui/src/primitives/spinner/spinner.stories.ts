import type { Meta, StoryObj } from '@storybook/angular-vite';

import { Spinner } from './spinner';

const meta: Meta<Spinner> = {
  title: 'Основные элементы/Индикатор загрузки',
  component: Spinner,
  args: { label: 'Загружаем мероприятия' },
};

export default meta;

export const Default: StoryObj<Spinner> = { name: 'Обычный' };
