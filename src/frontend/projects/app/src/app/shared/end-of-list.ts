import { DestroyRef, Directive, effect, ElementRef, inject, input, output } from '@angular/core';

/** Stands after the loaded part of a long list and tells when the user has scrolled to it. */
@Directive({ selector: '[appEndOfList]' })
export class EndOfList {
  /** How many items are loaded: after every new part the end is looked for again, it may still be on the screen. */
  readonly loaded = input.required<number>({ alias: 'appEndOfList' });
  readonly reached = output();

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const observer = new IntersectionObserver((entries) => {
      if (entries.at(-1)?.isIntersecting) {
        this.reached.emit();
      }
    });
    effect(() => {
      this.loaded();
      observer.unobserve(element);
      observer.observe(element);
    });
    inject(DestroyRef).onDestroy(() => {
      observer.disconnect();
    });
  }
}
