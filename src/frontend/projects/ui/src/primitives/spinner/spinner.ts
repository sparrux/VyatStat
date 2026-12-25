import { Component, input } from '@angular/core';

/** Something is loading. Without a label it is decorative: then the element around it tells about the loading. */
@Component({
  selector: 'vyat-spinner',
  template: '',
  styleUrl: './spinner.scss',
  host: {
    '[attr.role]': "label() ? 'status' : null",
    '[attr.aria-label]': 'label()',
    '[attr.aria-hidden]': 'label() ? null : true',
  },
})
export class Spinner {
  readonly label = input<string>();
}
