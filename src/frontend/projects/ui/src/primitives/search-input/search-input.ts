import { Component, input, model } from '@angular/core';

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
  /** The name of the field and its placeholder. */
  readonly label = input('Поиск');
}
