import { mkdirSync, mkdtempSync, realpathSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';

import { ESLint } from 'eslint';
import tseslint from 'typescript-eslint';
import { afterAll, beforeAll, describe, expect, it } from 'vitest';

import { boundariesConfig } from './boundaries.mjs';

const APP = 'projects/app/src/app';
const EVENTS = `${APP}/features/events`;
const IDENTITY = `${APP}/features/identity`;

const files = {
  domain: `${EVENTS}/domain/event.ts`,
  'data-access': `${EVENTS}/data-access/event-store.ts`,
  ui: `${EVENTS}/ui/event-card.ts`,
  pages: `${EVENTS}/pages/event-page.ts`,
  'feature index': `${EVENTS}/index.ts`,
  'other domain': `${IDENTITY}/domain/user.ts`,
  'other data-access': `${IDENTITY}/data-access/user-store.ts`,
  'other ui': `${IDENTITY}/ui/user-card.ts`,
  'other pages': `${IDENTITY}/pages/login-page.ts`,
  'other index': `${IDENTITY}/index.ts`,
  core: `${APP}/core/session.ts`,
  shared: `${APP}/shared/dates.ts`,
  api: `${APP}/api/client.ts`,
  'app root': `${APP}/app.ts`,
  '@vyat/ui': 'projects/ui/src/public-api.ts',
};

const allowed = [
  ['pages', 'ui'],
  ['pages', 'data-access'],
  ['pages', 'domain'],
  ['pages', '@vyat/ui'],
  ['pages', 'core'],
  ['pages', 'shared'],
  ['pages', 'other index'],
  ['pages', '@angular/core'],
  ['data-access', 'domain'],
  ['data-access', 'api'],
  ['data-access', 'core'],
  ['data-access', 'shared'],
  ['data-access', 'other index'],
  ['data-access', '@angular/core'],
  ['ui', 'domain'],
  ['ui', 'shared'],
  ['ui', '@vyat/ui'],
  ['ui', '@angular/core'],
  ['feature index', 'domain'],
  ['feature index', 'data-access'],
  ['feature index', 'ui'],
  ['app root', 'pages'],
  ['app root', 'other pages'],
  ['app root', 'shared'],
  ['app root', 'core'],
  ['app root', '@vyat/ui'],
  ['core', 'api'],
  ['core', 'shared'],
  ['core', '@vyat/ui'],
  ['@vyat/ui', '@angular/core'],
];

const targets = [...Object.keys(files), '@angular/core'];
const isAllowed = (from, to) => allowed.some(([source, target]) => source === from && target === to);
// Own index is a cycle, so it is forbidden for the layers like everything else outside the list
const forbidden = Object.keys(files)
  .filter((from) => !from.startsWith('other'))
  .flatMap((from) => targets.filter((to) => to !== from && !isAllowed(from, to)).map((to) => [from, to]))
  // Only the domain layer is closed to packages
  .filter(([from, to]) => to !== '@angular/core' || from === 'domain');

let root;
let eslint;

const importPath = (to) => (to.startsWith('@') ? to : join(root, files[to]).replace(/\.ts$/, ''));

async function importErrors(from, statement) {
  const [result] = await eslint.lintText(statement, { filePath: join(root, files[from]) });
  return result.messages.map((message) => message.ruleId ?? message.message);
}

describe('layer boundaries', () => {
  beforeAll(() => {
    root = realpathSync(mkdtempSync(join(tmpdir(), 'vyatstat-boundaries-')));
    for (const file of Object.values(files)) {
      mkdirSync(dirname(join(root, file)), { recursive: true });
      writeFileSync(join(root, file), 'export const value = 1;\n');
    }
    symlinkSync(resolve(import.meta.dirname, '../node_modules'), join(root, 'node_modules'), 'junction');
    const paths = { '@vyat/ui': [`./${files['@vyat/ui']}`] };
    writeFileSync(join(root, 'tsconfig.json'), JSON.stringify({ compilerOptions: { module: 'preserve', paths } }));

    eslint = new ESLint({
      cwd: root,
      overrideConfigFile: true,
      overrideConfig: [{ files: ['**/*.ts'], languageOptions: { parser: tseslint.parser } }, boundariesConfig(root)],
    });
  });

  afterAll(() => {
    rmSync(root, { recursive: true, force: true });
  });

  it.each(allowed)('lets %s import %s', async (from, to) => {
    expect(await importErrors(from, `import '${importPath(to)}';`)).toEqual([]);
  });

  it.each(forbidden)('does not let %s import %s', async (from, to) => {
    expect(await importErrors(from, `import '${importPath(to)}';`)).toEqual(['boundaries/dependencies']);
  });

  it('checks lazy imports', async () => {
    expect(await importErrors('ui', `import('${importPath('data-access')}');`)).toEqual(['boundaries/dependencies']);
  });

  it('does not let the application import the library by path', async () => {
    expect(await importErrors('pages', `import '../../../../../../ui/src/public-api';`)).toEqual([
      'no-restricted-imports',
    ]);
  });

  it('reports a file outside the known folders', async () => {
    const [result] = await eslint.lintText('export {};', { filePath: join(root, 'projects/other/file.ts') });

    expect(result.messages.map((message) => message.ruleId)).toEqual(['boundaries/no-unknown-files']);
  });
});
