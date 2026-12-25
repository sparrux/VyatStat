import { A11yModule, CdkTrapFocus } from '@angular/cdk/a11y';
import { NgTemplateOutlet } from '@angular/common';
import { afterNextRender, Component, input, output, TemplateRef, viewChild } from '@angular/core';

import { Button } from '../../primitives/button/button';
import { Icon } from '../../primitives/icon/icon';

export interface PopoverContext {
  /** Closes the card: `<ng-template let-close="close">`. */
  readonly close: () => void;
}

/** The card opened by `Popover`; it is not used on its own. */
@Component({
  selector: 'vyat-popover-card',
  imports: [A11yModule, Button, Icon, NgTemplateOutlet],
  templateUrl: './popover-card.html',
  styleUrl: './popover-card.scss',
})
export class PopoverCard {
  readonly heading = input.required<string>();
  readonly content = input.required<TemplateRef<PopoverContext>>();
  readonly closed = output();

  protected readonly context: PopoverContext = {
    close: () => {
      this.closed.emit();
    },
  };

  private readonly trap = viewChild.required(CdkTrapFocus);

  constructor() {
    // `Popover` returns the focus: the automatic capture of the trap would take it from where the user has clicked
    afterNextRender(() => {
      this.trap().focusTrap.focusInitialElement();
    });
  }
}
