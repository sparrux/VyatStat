import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button, Card } from '@vyat/ui';

@Component({
  selector: 'app-login-page',
  imports: [Button, Card, RouterLink],
  template: `
    <section vyatCard heading="Вход">
      <p>Здесь будут логин и пароль.</p>
      <a vyatButton variant="main" routerLink="/">Войти</a>
    </section>
  `,
})
export class LoginPage {}
