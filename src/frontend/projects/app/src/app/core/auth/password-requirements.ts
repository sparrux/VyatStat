import { Component, computed, input } from '@angular/core';
import { Icon } from '@vyat/ui';

import { passwordRequirements } from './user-rules';

/** What a new password must have, with a tick at everything it already has. */
@Component({
  selector: 'app-password-requirements',
  imports: [Icon],
  template: `
    <ul aria-label="Требования к паролю">
      @for (item of items(); track item.text) {
        <li [class.met]="item.met">
          <span class="mark"><vyat-icon name="check" /></span>
          {{ item.text }}
          @if (item.met) {
            <span class="state">— выполнено</span>
          }
        </li>
      }
    </ul>
  `,
  styleUrl: './password-requirements.scss',
})
export class PasswordRequirements {
  readonly password = input.required<string>();

  protected readonly items = computed(() =>
    passwordRequirements.map(({ text, isMet }) => ({ text, met: isMet(this.password()) })),
  );
}
