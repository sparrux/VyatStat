import { booleanAttribute, Component, input, model, output } from '@angular/core';

import { Button } from '../button/button';
import { Icon } from '../icon/icon';
import { TextInput } from '../text-input/text-input';

@Component({
  selector: 'vyat-search-input',
  imports: [Button, Icon, TextInput],
  templateUrl: './search-input.html',
  styleUrl: './search-input.scss',
})
export class SearchInput {
  readonly value = model('');
  /** The name of the field and, without `placeholder`, its placeholder. */
  readonly label = input('Поиск');
  readonly placeholder = input<string>();
  /** There is something to clear besides the text: the cross is visible in an empty field too. */
  readonly clearable = input(false, { transform: booleanAttribute });

  /** The cross has been pressed. The field gets the focus after that. */
  readonly cleared = output();
}
