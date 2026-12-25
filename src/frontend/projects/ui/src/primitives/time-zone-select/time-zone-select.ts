import { booleanAttribute, Component, computed, input, model, output } from '@angular/core';

import { Select } from '../select/select';
import { timeZoneOptions } from './time-zones';

/** An IANA time zone (`Europe/Moscow`). It is found by its name in Russian, by the offset and by its id. */
@Component({
  selector: 'vyat-time-zone-select',
  imports: [Select],
  template: `
    <vyat-select
      searchable
      placeholder="Выберите часовой пояс"
      [label]="label()"
      [options]="options()"
      [disabled]="disabled()"
      [(value)]="value"
      (touch)="touch.emit()"
    />
  `,
})
export class TimeZoneSelect {
  readonly value = model<string>();
  readonly disabled = input(false, { transform: booleanAttribute });
  /** The offsets are shown for this moment: they depend on the daylight saving time. */
  readonly at = input(new Date());
  /** The name of the control when it is not inside `Field`. */
  readonly label = input<string>();
  readonly touch = output();

  protected readonly options = computed(() => timeZoneOptions(this.at(), this.value()));
}
