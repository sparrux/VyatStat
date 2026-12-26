import { booleanAttribute, Component, input, model, output, signal, viewChild } from '@angular/core';

import { Button } from '../button/button';
import { Icon } from '../icon/icon';
import { TextInput } from '../text-input/text-input';

@Component({
  selector: 'vyat-password-input',
  imports: [Button, Icon, TextInput],
  templateUrl: './password-input.html',
  styleUrl: './password-input.scss',
})
export class PasswordInput {
  readonly value = model('');
  readonly disabled = input(false, { transform: booleanAttribute });
  /** Tells a password manager whether to fill in the saved password or to offer a new one. */
  readonly autocomplete = input<'current-password' | 'new-password'>('current-password');
  readonly touch = output();

  protected readonly shown = signal(false);

  private readonly control = viewChild.required<TextInput>('control');

  /** A form calls it to show the field with an error. */
  focus(options?: FocusOptions): void {
    this.control().element.focus(options);
  }
}
