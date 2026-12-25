import { booleanAttribute, Component, input } from '@angular/core';

import { Icon } from '../../primitives/icon/icon';
import { IconName } from '../../primitives/icon/icons';

/**
 * A message over the page about a problem with the connection. The result of an action is shown in its own place, not
 * here. Keep the component on the page and change `open`: a screen reader announces only changes. A button goes inside.
 */
@Component({
  selector: 'vyat-notice',
  imports: [Icon],
  template: `
    @if (open()) {
      <div class="notice">
        <vyat-icon [name]="icon()" />
        <span class="text">{{ text() }}</span>
        <ng-content />
      </div>
    }
  `,
  styleUrl: './notice.scss',
  host: { role: 'status' },
})
export class Notice {
  readonly open = input(false, { transform: booleanAttribute });
  readonly text = input.required<string>();
  readonly icon = input<IconName>('offline');
}
