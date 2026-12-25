import { booleanAttribute, Component, input, model, output } from '@angular/core';

import { nextId } from '../../utils/next-id';
import { Icon } from '../icon/icon';

@Component({
  selector: 'vyat-checkbox',
  imports: [Icon],
  templateUrl: './checkbox.html',
  styleUrl: './checkbox.scss',
})
export class Checkbox {
  readonly checked = model(false);
  readonly disabled = input(false, { transform: booleanAttribute });
  /** An explanation under the label. */
  readonly description = input<string>();
  readonly touch = output();

  protected readonly descriptionId = nextId('description');
}
