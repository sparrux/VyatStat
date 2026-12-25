import { Component, computed, input } from '@angular/core';

import { IconName, icons } from './icons';

/** A decorative icon: the meaning must also be in the text or in the label of the control around it. */
@Component({
  selector: 'vyat-icon',
  template: `
    <svg viewBox="0 0 24 24" aria-hidden="true">
      @for (path of paths(); track $index) {
        <path [attr.d]="path" />
      }
    </svg>
  `,
  styleUrl: './icon.scss',
})
export class Icon {
  readonly name = input.required<IconName>();

  protected readonly paths = computed<readonly string[]>(() => icons[this.name()]);
}
