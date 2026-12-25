import type { Meta, StoryObj } from '@storybook/angular-vite';

const meta: Meta = { title: 'Токены', tags: ['!autodocs'] };

export default meta;

type Story = StoryObj;

export const Colors: Story = {
  name: 'Цвета',
  render: () => ({
    props: {
      colors: [
        ['surface', 'Фон страницы, карточек и кнопок'],
        ['surface-raised', 'То, что выступает: метка, выбранная вкладка'],
        ['surface-pressed', 'Поле ввода и нажатая кнопка'],
        ['text-primary', 'Основной текст'],
        ['text-secondary', 'Второстепенный текст'],
        ['accent', 'Главная кнопка и то, что идёт сейчас'],
        ['accent-pressed', 'Нажатая главная кнопка'],
        ['on-accent', 'Текст на основном цвете'],
        ['divider', 'Разделитель и край недоступного'],
        ['outline', 'Край чекбокса и черновика'],
        ['focus', 'Обводка фокуса'],
        ['danger', 'Ошибка в поле'],
        ['backdrop', 'Затемнение под диалогом'],
      ],
    },
    template: `
      <dl class="grid">
        @for (color of colors; track color[0]) {
          <div>
            <dt><div class="sample" [style.background]="'var(--color-' + color[0] + ')'"></div>--color-{{ color[0] }}</dt>
            <dd>{{ color[1] }}</dd>
          </div>
        }
      </dl>`,
    styles: [
      `
        .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(12rem, 1fr)); gap: var(--space-6); margin: 0; }
        .sample { height: 4.5rem; margin-bottom: var(--space-2); border: 1px solid var(--color-divider); border-radius: var(--radius-medium); }
        dt { font-size: var(--font-size-small); }
        dd { margin: 0; color: var(--color-text-secondary); font-size: var(--font-size-caption); font-weight: 400; }
      `,
    ],
  }),
};

export const Typography: Story = {
  name: 'Шрифт',
  render: () => ({
    props: {
      lines: [
        ['title', 'bold', 'Ориентирование в зимнем лесу'],
        ['heading', 'bold', 'Участники'],
        ['body', 'medium', 'Открыть регистрацию'],
        ['body', 'regular', 'Учимся работать с картой и компасом на местности.'],
        ['small', 'medium', 'Название'],
        ['caption', 'bold', 'Опубликовано'],
      ],
    },
    template: `
      @for (line of lines; track line[2]) {
        <div class="line">
          <code>{{ line[0] }}, {{ line[1] }}</code>
          <span [class.title]="line[0] === 'title'" [style.font-size]="'var(--font-size-' + line[0] + ')'" [style.font-weight]="'var(--font-weight-' + line[1] + ')'">{{ line[2] }}</span>
        </div>
      }`,
    styles: [
      `
        .line { display: flex; flex-wrap: wrap; align-items: baseline; gap: var(--space-2) var(--space-6); padding: var(--space-3) 0; border-bottom: 1px solid var(--color-divider); }
        .title { letter-spacing: var(--letter-spacing-title); line-height: var(--line-height-title); }
        code { width: 9rem; color: var(--color-text-secondary); font-size: var(--font-size-caption); }
      `,
    ],
  }),
};

export const Spacing: Story = {
  name: 'Отступы и радиусы',
  render: () => ({
    props: { spaces: [1, 2, 3, 4, 5, 6, 8], radii: ['small', 'medium', 'large', 'full'] },
    template: `
      @for (space of spaces; track space) {
        <div class="line"><code>--space-{{ space }}</code><span class="bar" [style.width]="'var(--space-' + space + ')'"></span></div>
      }
      <div class="radii">
        @for (radius of radii; track radius) {
          <div><div class="box" [style.border-radius]="'var(--radius-' + radius + ')'"></div><code>--radius-{{ radius }}</code></div>
        }
      </div>`,
    styles: [
      `
        .line { display: flex; align-items: center; gap: var(--space-4); height: 2rem; }
        code { width: 6rem; font-size: var(--font-size-caption); }
        .bar { height: 1rem; background: var(--color-accent); border-radius: 3px; }
        .radii { display: flex; flex-wrap: wrap; gap: var(--space-6); margin-top: var(--space-6); }
        .box { width: 8rem; height: 4.5rem; margin-bottom: var(--space-3); box-shadow: var(--shadow-raised); }
      `,
    ],
  }),
};

export const Shadows: Story = {
  name: 'Тени',
  render: () => ({
    props: {
      shadows: [
        ['raised', 'Карточка'],
        ['raised-small', 'Кнопка, метка, аватар'],
        ['popup', 'Всплывающее'],
        ['hover', 'Кнопка под курсором'],
        ['pressed', 'Нажатая кнопка и поле'],
        ['accent-hover', 'Главная кнопка под курсором'],
        ['accent-pressed', 'Нажатая главная кнопка'],
      ],
    },
    template: `
      <div class="grid">
        @for (shadow of shadows; track shadow[0]) {
          <div>
            <div class="box" [class.accent]="shadow[0].startsWith('accent')" [style.box-shadow]="'var(--shadow-' + shadow[0] + ')'"></div>
            <div>--shadow-{{ shadow[0] }}</div>
            <div class="use">{{ shadow[1] }}</div>
          </div>
        }
      </div>`,
    styles: [
      `
        .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(12rem, 1fr)); gap: var(--space-8); font-size: var(--font-size-small); }
        .box { height: 5rem; margin-bottom: var(--space-4); border-radius: var(--radius-large); }
        .accent { background: var(--color-accent); }
        .use { color: var(--color-text-secondary); font-size: var(--font-size-caption); font-weight: 400; }
      `,
    ],
  }),
};
