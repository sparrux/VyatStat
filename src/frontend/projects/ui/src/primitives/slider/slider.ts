import { Component, ElementRef, inject } from '@angular/core';

/** A value from a range where the place matters more than the number. It needs an `aria-label`. */
@Component({
  selector: 'input[type=range][vyatSlider]',
  template: '',
  styleUrl: './slider.scss',
})
export class Slider {
  /** The native field: a template variable on it refers to this component. */
  readonly element = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;
}
