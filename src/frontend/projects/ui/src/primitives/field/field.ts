import { Component, computed, input, signal } from '@angular/core';

import { nextId } from '../../utils/next-id';
import { Icon } from '../icon/icon';

/** The label of a control and the text under it. The control inside takes its id, description and error from here. */
@Component({
  selector: 'vyat-field',
  imports: [Icon],
  templateUrl: './field.html',
  styleUrl: './field.scss',
})
export class Field {
  readonly label = input.required<string>();
  readonly hint = input<string>();
  /** What is wrong with the value; replaces the hint. */
  readonly error = input<string>();
  /** Why the value cannot be changed now. The control itself is disabled separately. */
  readonly disabledReason = input<string>();

  readonly controlId = nextId('control');
  readonly labelId = nextId('label');
  readonly noteId = nextId('note');
  /** Set by a control made of several elements: it is named by `labelId`, `for` does not suit it. */
  readonly group = signal(false);

  readonly invalid = computed(() => !!this.error() && !this.disabledReason());
  readonly describedBy = computed(() => (this.error() || this.hint() || this.disabledReason() ? this.noteId : null));
}
