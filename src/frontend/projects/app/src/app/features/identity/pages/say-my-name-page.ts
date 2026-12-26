import { Component, inject, input, signal } from '@angular/core';
import { form, FormField, FormRoot } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { Button, Icon } from '@vyat/ui';

import { refusalText } from '../../../core/api-errors';
import { Session } from '../../../core/auth/session';
import { nicknameRules } from '../../../core/auth/user-rules';
import { focusFirstError, shownError } from '../../../shared/form-errors';

/** The first page of a new user: the greeting waits for the name, and the name is the nickname. */
@Component({
  selector: 'app-say-my-name-page',
  imports: [Button, FormField, FormRoot, Icon],
  templateUrl: './say-my-name-page.html',
  styleUrl: './say-my-name-page.scss',
})
export class SayMyNamePage {
  /** The page the user wanted to open, from the address. */
  readonly returnUrl = input<string>();

  private readonly session = inject(Session);
  private readonly router = inject(Router);

  protected readonly failure = signal<string | null>(null);
  protected readonly form = form(
    signal({ nickname: '' }),
    (path) => {
      nicknameRules(path.nickname);
    },
    { submission: { action: () => this.save(), onInvalid: focusFirstError } },
  );
  protected readonly shownError = shownError;

  private async save(): Promise<undefined> {
    this.failure.set(null);
    try {
      await this.session.saveNickname(this.form().value().nickname.trim());
      await this.router.navigateByUrl(this.returnUrl() ?? '/');
    } catch (error) {
      this.failure.set(refusalText(error));
    }
  }
}
