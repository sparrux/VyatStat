import '../projects/ui/src/styles.scss';

import type { Preview } from '@storybook/angular-vite';

import { themes } from '../projects/ui/src/tokens/themes';

const preview: Preview = {
  globalTypes: {
    theme: {
      description: 'Тема',
      toolbar: {
        icon: 'mirror',
        items: themes.map(({ id, name }) => ({ value: id, title: name })),
        dynamicTitle: true,
      },
    },
  },
  initialGlobals: { theme: 'light' },
  decorators: [
    (story, { globals }) => {
      document.documentElement.dataset['theme'] = String(globals['theme']);
      return story();
    },
  ],
  parameters: {
    // The page takes its background from the theme
    backgrounds: { disable: true },
    a11y: { test: 'error' },
    controls: { expanded: true },
  },
  tags: ['autodocs'],
};

export default preview;
