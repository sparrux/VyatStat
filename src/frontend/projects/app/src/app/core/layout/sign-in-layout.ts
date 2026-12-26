import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/** The pages before the sign-in: the logo and a short description next to a form. */
@Component({
  selector: 'app-sign-in-layout',
  imports: [RouterOutlet],
  template: `
    <header>
      <img src="logo.svg" alt="" />
      <h1>VyatStat</h1>
      <p>Мероприятия тренировочной группы: планы, участники и роли в одном месте</p>
    </header>
    <main><router-outlet /></main>
  `,
  styleUrl: './sign-in-layout.scss',
})
export class SignInLayout {}
