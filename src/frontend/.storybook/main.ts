import { defineMain } from '@storybook/angular-vite/node';

export default defineMain({
  stories: ['../projects/**/*.stories.ts'],
  addons: ['@storybook/addon-docs', '@storybook/addon-a11y', '@storybook/addon-vitest'],
  framework: { name: '@storybook/angular-vite', options: { compodoc: false } },
  storySorts: [{ order: ['Токены', 'Основные элементы', 'Карточки', 'Составные компоненты', 'Мероприятия'] }],
  core: { disableTelemetry: true },
});
