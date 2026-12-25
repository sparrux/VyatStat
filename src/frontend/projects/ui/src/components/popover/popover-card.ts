import { A11yModule } from '@angular/cdk/a11y';
import { NgTemplateOutlet } from '@angular/common';
import { Component, input, output, TemplateRef } from '@angular/core';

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
}
