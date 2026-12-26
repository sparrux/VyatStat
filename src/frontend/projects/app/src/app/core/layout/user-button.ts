import { Component, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Bud, BudItem } from '@vyat/ui';

import { refusalOf } from '../api-errors';
import { Session } from '../auth/session';
import { ThemeSwitcher } from '../theme-switcher';
import { Profile } from './profile';

/** The button "A": the user and the site, the same on every page. */
@Component({
  selector: 'app-user-button',
  imports: [Bud, BudItem, Profile],
  templateUrl: './user-button.html',
  styleUrl: './user-button.scss',
})
export class UserButton {
  private readonly router = inject(Router);
  private readonly switcher = inject(ThemeSwitcher);
  private readonly session = inject(Session);

  protected readonly user = this.session.user;

  protected readonly otherTheme = computed(() =>
    this.switcher.theme() === 'dark'
      ? ({ id: 'light', label: 'Светлая тема' } as const)
      : ({ id: 'dark', label: 'Тёмная тема' } as const),
  );

  protected switchTheme(): void {
    this.switcher.choose(this.otherTheme().id);
  }

  protected async logOut(): Promise<void> {
    const { url } = this.router;
    // The user may stay on a page with unsaved changes
    if (!(await this.router.navigateByUrl('/login'))) {
      return;
    }
    try {
      await this.session.logOut();
    } catch (error) {
      // Still signed in, and the sign-in page would say the opposite
      await this.router.navigateByUrl(url);
      // Throws again what is not about a request
      refusalOf(error);
    }
  }
}
