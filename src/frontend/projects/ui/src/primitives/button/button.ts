import { booleanAttribute, Component, ElementRef, inject, input } from '@angular/core';

import { Spinner } from '../spinner/spinner';

/**
 * - `main`: the next step of the user, one on a card;
 * - `default`: any other action;
 * - `quiet`: a small action inside another element, it has no relief until the pointer is over it.
 */
export type ButtonVariant = 'main' | 'default' | 'quiet';

@Component({
  selector: 'button[vyatButton], a[vyatButton]',
  imports: [Spinner],
  template: `
    @if (loading()) {
      <vyat-spinner />
    }
    <span class="content"><ng-content /></span>
  `,
  styleUrl: './button.scss',
  host: {
    '[class]': 'variant()',
    '[class.small]': "size() === 'small'",
    '[class.round]': 'round()',
    '[class.loading]': 'loading()',
    '[attr.aria-busy]': 'loading() || null',
    '[attr.aria-disabled]': 'loading() || null',
  },
})
export class Button {
  readonly variant = input<ButtonVariant>('default');
  readonly size = input<'medium' | 'small'>('medium');
  /** A button with only an icon; it needs an `aria-label`. */
  readonly round = input(false, { transform: booleanAttribute });
  /** The action is running: the button keeps its size and the focus but does not react to clicks. */
  readonly loading = input(false, { transform: booleanAttribute });

  constructor() {
    // The capture phase goes before the click handlers of the button itself
    inject<ElementRef<HTMLElement>>(ElementRef).nativeElement.addEventListener(
      'click',
      (event) => {
        if (this.loading()) {
          event.preventDefault();
          event.stopImmediatePropagation();
        }
      },
      { capture: true },
    );
  }
}
