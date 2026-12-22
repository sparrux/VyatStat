import boundaries from 'eslint-plugin-boundaries';

// Dependency rules from docs/ru/architecture/overview.md. What is not allowed here is an error.
const APP = 'projects/app/src/app';

const layer = (name) => ({
  type: `feature-${name}`,
  pattern: `${APP}/features/*/${name}`,
  capture: ['feature'],
  partialMatch: false,
});
const folder = (type, pattern) => ({ type, pattern, partialMatch: false });

// The first matching descriptor wins: specific folders go before the folders that contain them.
const elements = [
  layer('domain'),
  layer('data-access'),
  layer('ui'),
  layer('pages'),
  // Files in the root of a feature: index.ts is its public API for other features
  { type: 'feature-api', pattern: `${APP}/features/*`, capture: ['feature'], partialMatch: false },
  folder('core', `${APP}/core`),
  folder('shared', `${APP}/shared`),
  folder('api', `${APP}/api`),
  folder('app', 'projects/app/src'),
  folder('ui-library', 'projects/ui/src'),
];

const sameFeature = { feature: '{{ from.element.captured.feature }}' };
const anotherFeature = { feature: '!{{ from.element.captured.feature }}' };

const allow = (from, ...to) => ({
  from: { element: { type: from } },
  allow: { to: { element: { types: to } } },
});
const allowLayers = (from, ...to) => ({
  from: { element: { type: from } },
  allow: { to: { element: { types: to, captured: sameFeature } } },
});
const allowOtherFeatures = (from) => ({
  from: { element: { type: from } },
  allow: { to: { element: { type: 'feature-api', captured: anotherFeature } } },
});

const policies = [
  // The domain layer is plain TypeScript: no Angular, no packages at all
  { from: { element: { type: '!feature-domain' } }, allow: { to: { module: { origin: 'external' } } } },

  allowLayers('feature-data-access', 'feature-domain'),
  allow('feature-data-access', 'api', 'core', 'shared'),
  allowOtherFeatures('feature-data-access'),

  allowLayers('feature-ui', 'feature-domain'),
  allow('feature-ui', 'shared', 'ui-library'),

  allowLayers('feature-pages', 'feature-ui', 'feature-data-access', 'feature-domain'),
  allow('feature-pages', 'core', 'shared', 'ui-library'),
  allowOtherFeatures('feature-pages'),

  allowLayers('feature-api', 'feature-ui', 'feature-data-access', 'feature-domain'),

  allow('core', 'api', 'shared', 'ui-library'),
  allow('app', 'feature-pages', 'core', 'shared', 'ui-library'),
];

/** @param {string} root The workspace folder; the test points it at a temporary project. */
export function boundariesConfig(root) {
  return {
    files: ['projects/**/*.ts'],
    plugins: { boundaries },
    settings: {
      'boundaries/root-path': root,
      'boundaries/legacy-templates': false,
      'boundaries/elements': elements,
      'import/resolver': { typescript: { project: `${root}/tsconfig.json` } },
    },
    rules: {
      'boundaries/no-unknown-files': 'error',
      'boundaries/dependencies': ['error', { default: 'disallow', checkAllOrigins: true, policies }],
      'no-restricted-imports': [
        'error',
        { patterns: [{ group: ['**/projects/ui/**', '**/ui/src/**'], message: 'Import the library as @vyat/ui.' }] },
      ],
    },
  };
}
