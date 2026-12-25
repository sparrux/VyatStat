import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { ThemeSwitcher } from './core/theme-switcher';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `<router-outlet />`,
})
export class App {
  constructor() {
    // Created with the application, so the page follows the theme of the system even without a control on it
    inject(ThemeSwitcher);
  }
}
