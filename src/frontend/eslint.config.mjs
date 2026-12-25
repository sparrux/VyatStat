import eslint from '@eslint/js';
import angular from 'angular-eslint';
import prettier from 'eslint-config-prettier';
import { defineConfig, globalIgnores } from 'eslint/config';
import tseslint from 'typescript-eslint';

import { boundariesConfig } from './eslint/boundaries.mjs';

const selectors = (prefix) => ({
  // A component on a native element (button, input) is an attribute: the element keeps its own behaviour
  '@angular-eslint/component-selector': [
    'error',
    [
      { type: 'element', prefix, style: 'kebab-case' },
      { type: 'attribute', prefix, style: 'camelCase' },
    ],
  ],
  '@angular-eslint/directive-selector': ['error', { type: 'attribute', prefix, style: 'camelCase' }],
});

export default defineConfig(
  // api/ is generated (tools/generators/api-client)
  globalIgnores(['.angular/', 'dist/', 'coverage/', 'storybook-static/', 'projects/app/src/app/api/']),
  { linterOptions: { reportUnusedDisableDirectives: 'error' } },
  {
    files: ['**/*.mjs'],
    extends: [eslint.configs.recommended],
    languageOptions: { globals: { process: 'readonly' } },
  },
  {
    files: ['projects/**/*.ts'],
    extends: [
      eslint.configs.recommended,
      tseslint.configs.strictTypeChecked,
      tseslint.configs.stylisticTypeChecked,
      angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    languageOptions: { parserOptions: { projectService: true, tsconfigRootDir: import.meta.dirname } },
    rules: {
      // Components are often classes with a decorator and no members
      '@typescript-eslint/no-extraneous-class': ['error', { allowWithDecorator: true }],
      'no-restricted-syntax': [
        'error',
        {
          selector: "Decorator[expression.callee.name='Component'] Property[key.name='styles']",
          message: 'Put the styles into a file (styleUrl): stylelint does not check inline styles.',
        },
      ],
    },
  },
  { files: ['projects/app/**/*.ts'], rules: selectors('app') },
  { files: ['projects/ui/**/*.ts'], rules: selectors('vyat') },
  boundariesConfig(import.meta.dirname),
  {
    files: ['**/*.html'],
    extends: [angular.configs.templateRecommended, angular.configs.templateAccessibility],
  },
  prettier,
);
