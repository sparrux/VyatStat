import {
  createFlexibleConnectedPositionStrategy,
  createOverlayRef,
  createRepositionScrollStrategy,
  OverlayRef,
} from '@angular/cdk/overlay';
import { ComponentPortal } from '@angular/cdk/portal';
import { DestroyRef, Directive, ElementRef, inject, Injector, input, signal, TemplateRef } from '@angular/core';

import { isOutside, ownsFocus } from '../../utils/overlay';
import { PopoverCard, PopoverContext } from './popover-card';

/** Opens a small card next to the button. Escape, a click outside and the cross close it. */
@Directive({
  selector: 'button[vyatPopover]',
  exportAs: 'vyatPopover',
  host: {
    'aria-haspopup': 'dialog',
    '[attr.aria-expanded]': 'opened()',
    '(click)': 'toggle()',
  },
})
export class Popover {
  readonly content = input.required<TemplateRef<PopoverContext>>({ alias: 'vyatPopover' });
  readonly heading = input.required<string>();

  readonly opened = signal(false);

  private readonly injector = inject(Injector);
  private readonly trigger = inject<ElementRef<HTMLButtonElement>>(ElementRef);
  private overlay?: OverlayRef;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.close();
    });
  }

  toggle(): void {
    if (this.opened()) {
      this.close();
    } else {
      this.open();
    }
  }

  open(): void {
    if (this.overlay) {
      return;
    }
    const overlay = createOverlayRef(this.injector, {
      positionStrategy: createFlexibleConnectedPositionStrategy(this.injector, this.trigger)
        .withPositions([
          { originX: 'end', originY: 'bottom', overlayX: 'end', overlayY: 'top', offsetY: 10 },
          { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 10 },
          { originX: 'end', originY: 'top', overlayX: 'end', overlayY: 'bottom', offsetY: -10 },
          { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -10 },
        ])
        .withFlexibleDimensions(false)
        .withViewportMargin(12)
        .withPush(),
      scrollStrategy: createRepositionScrollStrategy(this.injector),
    });
    this.overlay = overlay;

    const card = overlay.attach(new ComponentPortal(PopoverCard, null, this.injector));
    card.setInput('heading', this.heading());
    card.setInput('content', this.content());
    card.instance.closed.subscribe(() => {
      this.close();
    });
    overlay.keydownEvents().subscribe((event) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        this.close();
      }
    });
    overlay.outsidePointerEvents().subscribe(({ target }) => {
      if (isOutside(target as Element, this.trigger.nativeElement)) {
        this.close();
      }
    });
    this.opened.set(true);
  }

  close(): void {
    if (!this.overlay) {
      return;
    }
    const returnsFocus = ownsFocus(this.overlay.overlayElement);
    this.overlay.dispose();
    this.overlay = undefined;
    this.opened.set(false);
    if (returnsFocus) {
      this.trigger.nativeElement.focus();
    }
  }
}
