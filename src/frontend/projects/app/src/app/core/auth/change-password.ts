import { afterNextRender, Component, inject, output, signal } from '@angular/core';
import { form, FormField, FormRoot, TreeValidationResult } from '@angular/forms/signals';
import { Button, Field, PasswordInput } from '@vyat/ui';

import { PasswordRequirements } from './password-requirements';
import { Session } from './session';
import { filledIn, newPasswordRules } from './user-rules';
import { focusFirstError, shownError } from '../../shared/form-errors';

/** The form takes the focus when it appears; who shows it returns the focus after `closed`. */
@Component({
  selector: 'app-change-password',
  imports: [Button, Field, FormField, FormRoot, PasswordInput, PasswordRequirements],
  templateUrl: './change-password.html',
  styleUrl: './change-password.scss',
})
export class ChangePassword {
  readonly closed = output<'closed' | 'changed'>();

  private readonly session = inject(Session);

  protected readonly form = form(
    signal({ currentPassword: '', newPassword: '' }),
    (path) => {
      filledIn(path.currentPassword, 'Введите текущий пароль');
      newPasswordRules(path.newPassword);
    },
    { submission: { action: () => this.change(), onInvalid: focusFirstError } },
  );
  protected readonly shownError = shownError;

  constructor() {
    afterNextRender({
      read: () => {
        this.form.currentPassword().focusBoundControl();
      },
    });
  }

  private async change(): Promise<TreeValidationResult> {
    const { currentPassword, newPassword } = this.form().value();
    if ((await this.session.changePassword(currentPassword, newPassword)) === 'refused') {
      this.form.currentPassword().focusBoundControl();
      return { kind: 'refused', message: 'Неверный текущий пароль', fieldTree: this.form.currentPassword };
    }
    this.closed.emit('changed');
    return;
  }
}
