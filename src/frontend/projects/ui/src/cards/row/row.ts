import { booleanAttribute, Component, ElementRef, inject, input } from '@angular/core';

/**
 * A line of a list. On a button or a link the whole line is pressed; on other elements it is only a layout.
 * Elements with the `rowStart` and `rowEnd` attributes stand at its sides.
 */
@Component({
  selector: '[vyatRow]',
  template: `
    <ng-content select="[rowStart]" />
    <span class="text">
      <span class="heading">{{ heading() }}</span>
      @if (details(); as text) {
        <span class="details">{{ text }}</span>
      }
      <ng-content />
    </span>
    <ng-content select="[rowEnd]" />
  `,
  styleUrl: './row.scss',
  host: {
    '[class.interactive]': 'interactive',
    '[class.selected]': 'selected()',
    '[attr.aria-current]': 'selected() || null',
  },
})
export class Row {
  readonly heading = input.required<string>();
  readonly details = input<string>();
  readonly selected = input(false, { transform: booleanAttribute });

  protected readonly interactive = ['A', 'BUTTON'].includes(
    inject<ElementRef<HTMLElement>>(ElementRef).nativeElement.tagName,
  );
}
