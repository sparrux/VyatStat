import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { form, FormField, FormRoot, TreeValidationResult } from '@angular/forms/signals';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Button, Card, Field, PasswordInput, TextInput } from '@vyat/ui';

import { PasswordRequirements } from '../../../core/auth/password-requirements';
import { Session } from '../../../core/auth/session';
import { loginRules, newPasswordRules } from '../../../core/auth/user-rules';
import { focusFirstError, shownError } from '../../../shared/form-errors';

/** The registration by the link of an organizer: `/register#code=<code>`. The nickname is asked on the next page. */
@Component({
  selector: 'app-register-page',
  imports: [Button, Card, Field, FormField, FormRoot, PasswordInput, PasswordRequirements, RouterLink, TextInput],
  templateUrl: './register-page.html',
  styleUrl: './user-form.scss',
})
export class RegisterPage {
  private readonly session = inject(Session);
  private readonly router = inject(Router);
  private readonly fragment = toSignal(inject(ActivatedRoute).fragment);

  protected readonly inviteCode = computed(() => new URLSearchParams(this.fragment() ?? '').get('code'));
  protected readonly refused = signal(false);
  protected readonly form = form(
    signal({ login: '', password: '' }),
    (path) => {
      loginRules(path.login);
      newPasswordRules(path.password);
    },
    { submission: { action: () => this.register(), onInvalid: focusFirstError } },
  );
  protected readonly shownError = shownError;

  private async register(): Promise<TreeValidationResult> {
    this.refused.set(false);
    const { login, password } = this.form().value();
    const result = await this.session.register(this.inviteCode() ?? '', login.trim(), password);
    switch (result) {
      case 'login-taken':
        return { kind: 'login-taken', message: 'Этот логин уже занят', fieldTree: this.form.login };
      case 'refused':
        this.refused.set(true);
        return;
      case 'done':
        await this.router.navigateByUrl('/welcome/say-my-name');
        return;
    }
  }
}
