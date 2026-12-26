import { Component, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Bud, BudItem } from '@vyat/ui';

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
    // The user may stay on a page with unsaved changes
    if (await this.router.navigateByUrl('/login')) {
      this.session.logOut();
    }
  }
}
