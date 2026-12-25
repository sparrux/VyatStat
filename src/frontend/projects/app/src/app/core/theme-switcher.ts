import { computed, DOCUMENT, effect, inject, Injectable, signal } from '@angular/core';
import { isThemeId, ThemeId } from '@vyat/ui';

// The script in index.html applies the theme before the application starts and uses the same key.
const STORAGE_KEY = 'theme';

/** The theme chosen by the user, or the theme of the system until they choose one. */
@Injectable({ providedIn: 'root' })
export class ThemeSwitcher {
  private readonly document = inject(DOCUMENT);
  private readonly systemDark = this.document.defaultView?.matchMedia('(prefers-color-scheme: dark)');
  private readonly systemTheme = signal<ThemeId>(this.systemDark?.matches ? 'dark' : 'light');
  private readonly chosen = signal(this.read());

  readonly theme = computed(() => this.chosen() ?? this.systemTheme());

  constructor() {
    this.systemDark?.addEventListener('change', ({ matches }) => {
      this.systemTheme.set(matches ? 'dark' : 'light');
    });
    effect(() => {
      this.document.documentElement.dataset['theme'] = this.theme();
    });
  }

  choose(theme: ThemeId): void {
    this.chosen.set(theme);
    try {
      this.document.defaultView?.localStorage.setItem(STORAGE_KEY, theme);
    } catch {
      // The storage is blocked or full: the theme changes until the page is closed
    }
  }

  private read(): ThemeId | undefined {
    try {
      const saved = this.document.defaultView?.localStorage.getItem(STORAGE_KEY);
      return isThemeId(saved) ? saved : undefined;
    } catch {
      return undefined;
    }
  }
}
