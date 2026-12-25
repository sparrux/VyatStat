import { booleanAttribute, Component, inject, input, model, output } from '@angular/core';

import { nextId } from '../../utils/next-id';
import { Option } from '../../utils/option';
import { Field } from '../field/field';

/** Two to four short choices that are all visible. Longer lists go to `Select`. */
@Component({
  selector: 'vyat-segmented',
  templateUrl: './segmented.html',
  styleUrl: './segmented.scss',
  host: {
    role: 'radiogroup',
    '[attr.aria-label]': 'field ? null : label()',
    '[attr.aria-labelledby]': 'field?.labelId',
    '[attr.aria-describedby]': 'field?.describedBy()',
    '[attr.aria-invalid]': 'field?.invalid() || null',
  },
})
export class Segmented<T> {
  readonly options = input.required<readonly Option<T>[]>();
  readonly value = model<T>();
  readonly disabled = input(false, { transform: booleanAttribute });
  /** The name of the group when it is not inside `Field`. */
  readonly label = input<string>();
  readonly touch = output();

  protected readonly field = inject(Field, { optional: true });
  protected readonly name = nextId('segmented');

  constructor() {
    this.field?.group.set(true);
  }
}
