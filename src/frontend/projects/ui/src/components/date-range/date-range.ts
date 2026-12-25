import { Component, computed, input, model } from '@angular/core';

import { Field } from '../../primitives/field/field';
import { TextInput } from '../../primitives/text-input/text-input';

/** Two dates as `2027-01-31`; an empty string means that the range has no border on that side. */
@Component({
  selector: 'vyat-date-range',
  imports: [Field, TextInput],
  templateUrl: './date-range.html',
  styleUrl: './date-range.scss',
  host: { role: 'group', '[attr.aria-label]': 'label()' },
})
export class DateRange {
  readonly from = model('');
  readonly to = model('');
  readonly label = input('Промежуток дат');

  // Dates in this format are compared as text
  readonly invalid = computed(() => !!this.from() && !!this.to() && this.to() < this.from());
}
