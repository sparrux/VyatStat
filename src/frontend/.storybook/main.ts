import { defineMain } from '@storybook/angular-vite/node';

export default defineMain({
  stories: ['../projects/**/*.stories.ts'],
  addons: ['@storybook/addon-docs', '@storybook/addon-a11y', '@storybook/addon-vitest'],
  framework: { name: '@storybook/angular-vite', options: { compodoc: false } },
  storySorts: [{ order: ['Токены', 'Основные элементы', 'Карточки', 'Составные компоненты', 'Мероприятия'] }],
  core: { disableTelemetry: true },
  viteFinal: (config) => {
    // Found only when its story is opened, it would be bundled in the middle of a run together with a second Angular
    const optimizeDeps = config.optimizeDeps ?? {};
    return {
      ...config,
      optimizeDeps: { ...optimizeDeps, include: [...(optimizeDeps.include ?? []), '@angular/forms/signals'] },
    };
  },
});
