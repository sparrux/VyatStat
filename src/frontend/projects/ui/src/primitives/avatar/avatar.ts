import { Component, computed, input, linkedSignal } from '@angular/core';

/** A picture or, without it, the first letter of the name. Decorative: the name itself is written next to it. */
@Component({
  selector: 'vyat-avatar',
  template: `
    {{ letter() }}
    @if (visibleSrc(); as src) {
      <img alt="" [src]="src" (error)="visibleSrc.set(undefined)" />
    }
  `,
  styleUrl: './avatar.scss',
  host: { 'aria-hidden': 'true', '[class]': 'size()' },
})
export class Avatar {
  readonly name = input.required<string>();
  readonly src = input<string>();
  readonly size = input<'small' | 'medium' | 'large'>('medium');

  // A picture that failed to load gives way to the letter until another one is set
  protected readonly visibleSrc = linkedSignal(() => this.src());
  protected readonly letter = computed(() => Array.from(this.name().trim())[0]?.toUpperCase() ?? '');
}
