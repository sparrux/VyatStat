import { Component, ElementRef, HostAttributeToken, inject } from '@angular/core';

import { Field } from '../field/field';

/** A native field: one line, several lines or a date and time (`type="datetime-local"`). */
@Component({
  selector: 'input[vyatInput], textarea[vyatInput]',
  template: '',
  styleUrl: './text-input.scss',
  host: {
    '[attr.id]': 'id',
    '[attr.aria-describedby]': 'field?.describedBy()',
    '[attr.aria-invalid]': 'field?.invalid() || null',
  },
})
export class TextInput {
  /** The native field: a template variable on it refers to this component. */
  readonly element = inject<ElementRef<HTMLInputElement | HTMLTextAreaElement>>(ElementRef).nativeElement;

  protected readonly field = inject(Field, { optional: true });
  protected readonly id = inject(new HostAttributeToken('id'), { optional: true }) ?? this.field?.controlId;
}
