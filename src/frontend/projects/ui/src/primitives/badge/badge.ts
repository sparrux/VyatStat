import { booleanAttribute, Component, input } from '@angular/core';

import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

/**
 * A state told by the relief and the icon, not by a color:
 * `dashed` is not ready, `raised` is ahead, `filled` is happening now, `pressed` is over, `plain` is a note.
 */
export type BadgeVariant = 'plain' | 'dashed' | 'raised' | 'filled' | 'pressed';

@Component({
  selector: 'vyat-badge',
  imports: [Icon],
  template: `
    @if (icon(); as name) {
      <vyat-icon [name]="name" />
    }
    <span><ng-content /></span>
  `,
  styleUrl: './badge.scss',
  host: { '[class]': 'variant()', '[class.struck]': 'struck()' },
})
export class Badge {
  readonly variant = input<BadgeVariant>('plain');
  readonly icon = input<IconName>();
  /** Crosses the text out: it did not happen. */
  readonly struck = input(false, { transform: booleanAttribute });
}
