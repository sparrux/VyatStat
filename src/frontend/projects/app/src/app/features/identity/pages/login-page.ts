import { Component, inject, input, signal } from '@angular/core';
import { form, FormField, FormRoot } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { Button, Card, Field, PasswordInput, TextInput } from '@vyat/ui';

import { refusalText } from '../../../core/api-errors';
import { Session } from '../../../core/auth/session';
import { filledIn } from '../../../core/auth/user-rules';
import { Failure } from '../../../shared/failure';
import { focusFirstError, shownError } from '../../../shared/form-errors';

@Component({
  selector: 'app-login-page',
  imports: [Button, Card, Failure, Field, FormField, FormRoot, PasswordInput, TextInput],
  templateUrl: './login-page.html',
  styleUrl: './user-form.scss',
})
export class LoginPage {
  /** The page the user wanted to open before the sign-in, from the address. */
  readonly returnUrl = input<string>();

  private readonly session = inject(Session);
  private readonly router = inject(Router);

  // Not an error of the form: the same login and password can be sent again, for example when the lock is over
  protected readonly refused = signal(false);
  protected readonly failure = signal<string | null>(null);
  protected readonly form = form(
    signal({ login: '', password: '' }),
    (path) => {
      filledIn(path.login, 'Введите логин');
      filledIn(path.password, 'Введите пароль');
    },
    { submission: { action: () => this.logIn(), onInvalid: focusFirstError } },
  );
  protected readonly shownError = shownError;

  private async logIn(): Promise<undefined> {
    this.refused.set(false);
    this.failure.set(null);
    const { login, password } = this.form().value();
    try {
      if ((await this.session.logIn(login.trim(), password)) === 'refused') {
        this.refused.set(true);
        return;
      }
      await this.router.navigateByUrl(this.returnUrl() ?? '/');
    } catch (error) {
      this.failure.set(refusalText(error));
    }
  }
}
