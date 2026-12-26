import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { UserButton } from './user-button';

/** The pages of a signed-in user. The button "A" stands in the top right corner; a page leaves its place free. */
@Component({
  selector: 'app-main-layout',
  imports: [RouterOutlet, UserButton],
  template: `
    <app-user-button />
    <main><router-outlet /></main>
  `,
  styleUrl: './main-layout.scss',
})
export class MainLayout {}
