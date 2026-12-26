import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button, Card } from '@vyat/ui';

@Component({
  selector: 'app-register-page',
  imports: [Button, Card, RouterLink],
  template: `
    <section vyatCard heading="Регистрация">
      <p>Здесь будут логин, пароль и никнейм.</p>
      <a vyatButton variant="main" routerLink="/">Зарегистрироваться</a>
    </section>
  `,
})
export class RegisterPage {}
