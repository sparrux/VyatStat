import { Component, input } from '@angular/core';

import { Icon } from '../../primitives/icon/icon';
import { IconName } from '../../primitives/icon/icons';

/** There is nothing to show here: why, and the buttons with what to do about it. */
@Component({
  selector: 'vyat-empty-state',
  imports: [Icon],
  template: `
    <div class="icon"><vyat-icon [name]="icon()" /></div>
    <p class="heading">{{ heading() }}</p>
    @if (text(); as value) {
      <p class="text">{{ value }}</p>
    }
    <div class="actions"><ng-content /></div>
  `,
  styleUrl: './empty-state.scss',
})
export class EmptyState {
  readonly icon = input.required<IconName>();
  readonly heading = input.required<string>();
  readonly text = input<string>();
}
