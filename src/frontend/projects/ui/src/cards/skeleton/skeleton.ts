import { Component, input } from '@angular/core';

/** The place of content that is loading. The size is set with styles; the block around it gets `aria-busy`. */
@Component({
  selector: 'vyat-skeleton',
  template: '',
  styleUrl: './skeleton.scss',
  host: { 'aria-hidden': 'true', '[class]': 'shape()' },
})
export class Skeleton {
  readonly shape = input<'line' | 'circle' | 'block'>('line');
}
