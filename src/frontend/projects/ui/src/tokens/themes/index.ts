/** The registry of themes. A new theme is a file of values next to this one and an entry here. */
export const themes = [
  { id: 'light', name: 'Светлая' },
  { id: 'dark', name: 'Тёмная' },
] as const;

export type ThemeId = (typeof themes)[number]['id'];

export const isThemeId = (value: unknown): value is ThemeId => themes.some(({ id }) => id === value);
