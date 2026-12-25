// The themes as files: what the type checker and the linters cannot see (ADR-020).
import { readdirSync, readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';

import stylelint from 'stylelint';
import { describe, expect, it } from 'vitest';

import { themes } from '../projects/ui/src/tokens/themes/index.ts';

const root = resolve(import.meta.dirname, '..');
const themesFolder = join(root, 'projects/ui/src/tokens/themes');
const ids = themes.map(({ id }) => id);

const tokens = (id) => {
  const text = readFileSync(join(themesFolder, `${id}.scss`), 'utf8');
  return Object.fromEntries([...text.matchAll(/(--[\w-]+):\s*([^;]+);/g)].map(([, name, value]) => [name, value]));
};

describe('Theme files', () => {
  it('match the registry', () => {
    const files = readdirSync(themesFolder).filter((name) => name.endsWith('.scss'));

    expect(files.sort()).toEqual(ids.map((id) => `${id}.scss`).sort());
  });

  it.each(ids)('declare the same tokens: %s', (id) => {
    expect(Object.keys(tokens(id)).sort()).toEqual(Object.keys(tokens(ids[0])).sort());
  });
});

describe('Theme contrast (WCAG AA)', () => {
  const luminance = (color) => {
    const [l, c, h] = color
      .match(/oklch\(([\d.]+)% ([\d.]+) ([\d.]+)deg\)/)
      .slice(1)
      .map(Number);
    const a = c * Math.cos((h * Math.PI) / 180);
    const b = c * Math.sin((h * Math.PI) / 180);
    const long = (l / 100 + 0.3963377774 * a + 0.2158037573 * b) ** 3;
    const medium = (l / 100 - 0.1055613458 * a - 0.0638541728 * b) ** 3;
    const short = (l / 100 - 0.0894841775 * a - 1.291485548 * b) ** 3;
    const linear = [
      4.0767416621 * long - 3.3077115913 * medium + 0.2309699292 * short,
      -1.2684380046 * long + 2.6097574011 * medium - 0.3413193965 * short,
      -0.0041960863 * long - 0.7034186147 * medium + 1.707614701 * short,
    ].map((value) => Math.min(1, Math.max(0, value)));
    return 0.2126 * linear[0] + 0.7152 * linear[1] + 0.0722 * linear[2];
  };
  const contrast = (first, second) => {
    const [dark, light] = [luminance(first), luminance(second)].sort((x, y) => x - y);
    return (light + 0.05) / (dark + 0.05);
  };
  const surfaces = ['surface', 'surface-raised', 'surface-pressed'];
  const pairs = [
    ...surfaces.flatMap((surface) => [
      ['text-primary', surface, 4.5],
      ['text-secondary', surface, 4.5],
      ['focus', surface, 3],
    ]),
    ['danger', 'surface', 4.5],
    ['danger', 'surface-pressed', 4.5],
    ['on-accent', 'accent', 4.5],
    ['on-accent', 'accent-pressed', 4.5],
    ['accent', 'surface', 3],
    ['outline', 'surface', 3],
  ];

  it.each(ids.flatMap((id) => pairs.map((pair) => [id, ...pair])))(
    '%s: %s on %s is at least %s:1',
    (id, front, back, min) => {
      const theme = tokens(id);

      expect(contrast(theme[`--color-${front}`], theme[`--color-${back}`])).toBeGreaterThanOrEqual(min);
    },
  );
});

describe('Theme script in index.html', () => {
  const html = readFileSync(join(root, 'projects/app/src/index.html'), 'utf8');
  const script = html.match(/<script>([\s\S]*?)<\/script>/)[1];
  const run = (saved, systemDark = false) => {
    const dataset = {};
    const localStorage = {
      getItem: (key) => {
        if (saved instanceof Error) throw saved;
        return key === 'theme' ? saved : null;
      },
    };
    new Function('localStorage', 'matchMedia', 'document', script)(localStorage, () => ({ matches: systemDark }), {
      documentElement: { dataset },
    });
    return dataset.theme;
  };

  it.each(ids)('applies every saved theme of the registry: %s', (id) => {
    expect(run(id, id === 'light')).toBe(id);
  });

  it.each([
    ['nothing is saved', null],
    ['the saved theme does not exist', 'sepia'],
    ['the storage is blocked', new Error('blocked')],
  ])('takes the theme of the system when %s', (_, saved) => {
    expect(run(saved, true)).toBe('dark');
    expect(run(saved, false)).toBe('light');
  });
});

describe('Raw colors', () => {
  const lint = async (file, color) => {
    const { results } = await stylelint.lint({
      code: `.card {\n  color: ${color};\n}\n`,
      codeFilename: join(root, file),
      configFile: join(root, 'stylelint.config.mjs'),
    });
    return results[0].warnings.map(({ rule }) => rule);
  };
  const component = 'projects/app/src/app/features/events/ui/event-card.scss';

  it.each(['#fff', 'white', 'rgb(0 0 0)', 'oklch(50% 0 0deg)'])('are an error in a component: %s', async (color) => {
    expect(await lint(component, color)).not.toEqual([]);
  });

  it('are allowed in a theme file', async () => {
    expect(await lint('projects/ui/src/tokens/themes/light.scss', 'oklch(50% 0 0deg)')).toEqual([]);
  });

  it('are not needed with tokens', async () => {
    expect(await lint(component, 'var(--color-text-primary)')).toEqual([]);
  });
});
