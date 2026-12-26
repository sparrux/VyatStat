import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { Session } from './core/auth/session';
import { ConnectionNotice } from './core/connection/connection-notice';
import { ThemeSwitcher } from './core/theme-switcher';

@Component({
  selector: 'app-root',
  imports: [ConnectionNotice, RouterOutlet],
  template: `
    <app-connection-notice />
    <router-outlet />
  `,
})
export class App {
  constructor() {
    // Created with the application, so the page follows the theme of the system even without a control on it
    inject(ThemeSwitcher);
    // The sign-in page has no guard that would do it, but needs the CSRF token and the message about the connection
    void inject(Session).load();
  }
}
