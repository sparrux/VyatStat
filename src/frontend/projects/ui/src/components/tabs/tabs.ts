import { NgTemplateOutlet } from '@angular/common';
import {
  Component,
  computed,
  contentChildren,
  ElementRef,
  input,
  model,
  TemplateRef,
  viewChild,
  viewChildren,
} from '@angular/core';

import { nextId } from '../../utils/next-id';

@Component({
  selector: 'vyat-tab',
  template: '<ng-template><ng-content /></ng-template>',
})
export class Tab {
  readonly key = input.required<string>();
  readonly label = input.required<string>();
  /** How many items are inside; zero is not shown. */
  readonly count = input<number>();

  readonly content = viewChild.required(TemplateRef);
}

/** Switches the content in place. Until a tab is chosen, the first one is open. */
@Component({
  selector: 'vyat-tabs',
  imports: [NgTemplateOutlet],
  templateUrl: './tabs.html',
  styleUrl: './tabs.scss',
})
export class Tabs {
  readonly selected = model<string>();
  /** The name of the list of tabs for a screen reader. */
  readonly label = input.required<string>();

  protected readonly id = nextId('tabs');
  protected readonly tabs = contentChildren(Tab);
  protected readonly current = computed(
    () => this.tabs().find((tab) => tab.key() === this.selected()) ?? this.tabs().at(0),
  );

  private readonly buttons = viewChildren<ElementRef<HTMLButtonElement>>('button');

  protected onKeydown(event: KeyboardEvent, index: number): void {
    const count = this.tabs().length;
    const next = {
      ArrowRight: (index + 1) % count,
      ArrowLeft: (index - 1 + count) % count,
      Home: 0,
      End: count - 1,
    }[event.key];
    if (next === undefined) {
      return;
    }
    event.preventDefault();
    this.selected.set(this.tabs()[next].key());
    this.buttons()[next].nativeElement.focus();
  }
}
