import { TestBed } from '@angular/core/testing';

import { ThemeSwitcher } from './theme-switcher';

describe('ThemeSwitcher', () => {
  let changeSystem: (dark: boolean) => void;

  const systemIs = (dark: boolean) => {
    const media = Object.assign(new EventTarget(), { matches: dark });
    vi.stubGlobal('matchMedia', () => media);
    changeSystem = (matches) => {
      media.dispatchEvent(Object.assign(new Event('change'), { matches }));
    };
  };
  const start = () => {
    const switcher = TestBed.inject(ThemeSwitcher);
    TestBed.tick();
    return switcher;
  };
  const pageTheme = () => document.documentElement.dataset['theme'];

  beforeEach(() => {
    localStorage.clear();
    systemIs(false);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  it('takes the theme of the system until the user chooses one', () => {
    systemIs(true);

    start();

    expect(pageTheme()).toBe('dark');
    expect(localStorage.getItem('theme')).toBeNull();
  });

  it('follows a change of the system theme', () => {
    start();

    changeSystem(true);
    TestBed.tick();

    expect(pageTheme()).toBe('dark');
  });

  it('applies and saves the chosen theme', () => {
    const switcher = start();

    switcher.choose('dark');
    TestBed.tick();

    expect(pageTheme()).toBe('dark');
    expect(localStorage.getItem('theme')).toBe('dark');
  });

  it('keeps the chosen theme when the system theme changes', () => {
    // Given
    localStorage.setItem('theme', 'light');
    const switcher = start();

    // When
    changeSystem(true);
    TestBed.tick();

    // Then
    expect(switcher.theme()).toBe('light');
    expect(pageTheme()).toBe('light');
  });

  it('ignores a saved theme that does not exist', () => {
    localStorage.setItem('theme', 'sepia');

    expect(start().theme()).toBe('light');
  });

  it('works when the storage is blocked', () => {
    // Given
    const blocked = () => {
      throw new DOMException('Blocked', 'SecurityError');
    };
    vi.stubGlobal('localStorage', { getItem: blocked, setItem: blocked, clear: () => undefined });
    const switcher = start();

    // When
    switcher.choose('dark');
    TestBed.tick();

    // Then
    expect(pageTheme()).toBe('dark');
  });
});
