import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  signal,
  viewChild,
} from '@angular/core';
import { form, FormField, FormRoot } from '@angular/forms/signals';
import { Button, Field, TextInput } from '@vyat/ui';

import { refusalText } from '../api-errors';
import { ChangePassword } from '../auth/change-password';
import { Session, User } from '../auth/session';
import { nicknameRules } from '../auth/user-rules';
import { Failure } from '../../shared/failure';
import { focusFirstError, shownError } from '../../shared/form-errors';

/** The section "Профиль" of the button "A": the nickname and the password are changed in place. */
@Component({
  selector: 'app-profile',
  imports: [Button, ChangePassword, Failure, Field, FormField, FormRoot, TextInput],
  templateUrl: './profile.html',
  styleUrl: './profile.scss',
})
export class Profile {
  readonly user = input.required<User>();

  private readonly session = inject(Session);
  private readonly injector = inject(Injector);
  private readonly passwordButton = viewChild<unknown, ElementRef<HTMLElement>>('passwordButton', { read: ElementRef });

  protected readonly form = form(
    // What the user is typing stays when the user is read again
    linkedSignal<string, { nickname: string }>({
      source: () => this.user().nickname ?? '',
      computation: (saved, previous) =>
        previous && previous.value.nickname.trim() !== previous.source ? previous.value : { nickname: saved },
    }),
    (path) => {
      nicknameRules(path.nickname);
    },
    { submission: { action: () => this.saveNickname(), onInvalid: focusFirstError } },
  );
  protected readonly shownError = shownError;
  protected readonly changed = computed(() => this.form.nickname().value().trim() !== this.user().nickname);
  protected readonly saved = signal(false);
  protected readonly failure = signal<string | null>(null);
  protected readonly password = signal<'closed' | 'open' | 'changed'>('closed');

  protected closePassword(result: 'closed' | 'changed'): void {
    this.password.set(result);
    // The fields disappear together with the focus
    afterNextRender({ read: () => this.passwordButton()?.nativeElement.focus() }, { injector: this.injector });
  }

  private async saveNickname(): Promise<undefined> {
    if (!this.changed()) {
      return;
    }
    this.failure.set(null);
    try {
      await this.session.saveNickname(this.form().value().nickname.trim());
      this.saved.set(true);
    } catch (error) {
      this.failure.set(refusalText(error));
    }
  }
}
