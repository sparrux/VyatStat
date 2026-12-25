import { Component, input } from '@angular/core';

/** The surface of a block. An element with the `cardAction` attribute stands at the end of the heading. */
@Component({
  selector: '[vyatCard]',
  template: `
    @if (heading(); as text) {
      <header>
        <h3>{{ text }}</h3>
        <ng-content select="[cardAction]" />
      </header>
    }
    <ng-content />
  `,
  styleUrl: './card.scss',
})
export class Card {
  readonly heading = input<string>();
}
