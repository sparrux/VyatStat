import { booleanAttribute, Component, computed, input, model, output } from '@angular/core';

import { Select } from '../select/select';
import { isListed, timeZoneOptions } from './time-zones';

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

  // The list is slow to build, so another choice from it must not build it again
  private readonly unlisted = computed(() => {
    const value = this.value();
    return value && !isListed(value) ? value : undefined;
  });
  protected readonly options = computed(() => timeZoneOptions(this.at(), this.unlisted()));
}
