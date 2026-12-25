import { storybookTest } from '@storybook/addon-vitest/vitest-plugin';
import { playwright } from '@vitest/browser-playwright';
import { defineConfig } from 'vitest/config';

import { themes } from './projects/ui/src/tokens/themes';

// The unit tests of the application and the library are run by `ng test`, not from here.
export default defineConfig({
  test: {
    projects: [
      { test: { name: 'rules', include: ['{eslint,checks}/**/*.test.mjs'] } },
      // Every story in every theme: it renders, its play function passes, axe finds nothing
      ...themes.map(({ id }) => ({
        plugins: [storybookTest({ configDir: '.storybook', initialGlobals: { theme: id } })],
        test: {
          name: `stories-${id}`,
          browser: {
            enabled: true,
            headless: true,
            provider: playwright(),
            instances: [{ browser: 'chromium' as const }],
          },
        },
      })),
    ],
  },
});
