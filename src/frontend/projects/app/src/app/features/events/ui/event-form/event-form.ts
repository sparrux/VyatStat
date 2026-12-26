import {
  Component,
  computed,
  effect,
  ElementRef,
  input,
  linkedSignal,
  model,
  output,
  untracked,
  viewChild,
} from '@angular/core';
import { disabled, FieldTree, form, FormField, FormRoot, submit, validate } from '@angular/forms/signals';
import { Button, Field, Option, Segmented, TextInput, TimeZoneSelect } from '@vyat/ui';

import { focusFirstError, shownError } from '../../../../shared/form-errors';
import { dateTime } from '../../domain/date-text';
import { EventPrivacy, RegistrationPolicy } from '../../domain/event-details';
import { EventStatus } from '../../domain/event-item';
import {
  descriptionError,
  endError,
  EventValues,
  lockReason,
  nameError,
  rangeOfValues,
  startError,
} from '../../domain/event-values';
import { browserTimeZone, toLocalTime } from '../../domain/zoned-time';

/** In milliseconds. */
const ZONES_DELAY = 300;

const failed = (message: string | undefined) => (message ? { kind: 'event-rule', message } : undefined);

/** One form for a new event and for an existing one. Its values are outside, the timeline changes the dates too. */
@Component({
  selector: 'app-event-form',
  imports: [Button, Field, FormField, FormRoot, Segmented, TextInput, TimeZoneSelect],
  templateUrl: './event-form.html',
  styleUrl: './event-form.scss',
})
export class EventForm {
  readonly values = model.required<EventValues>();
  /** The status of the event that is edited; `null` for a new one. */
  readonly status = input.required<EventStatus | null>();
  readonly now = input.required<number>();
  /** Called only with valid values, returns the id of the event. */
  readonly save = input.required<(values: EventValues) => Promise<string>>();

  /** The button has saved the form. */
  readonly saved = output<string>();
  readonly closed = output();

  protected readonly privacies: readonly Option<EventPrivacy>[] = [
    { value: 'public', label: 'Все' },
    { value: 'private', label: 'Только участники' },
  ];
  protected readonly policies: readonly Option<RegistrationPolicy>[] = [
    { value: 'manual', label: 'Вручную' },
    { value: 'auto', label: 'Автоматически' },
  ];

  protected readonly form = form(
    this.values,
    (path) => {
      const locked = { when: () => lockReason(this.status()) ?? false };
      disabled(path.name, locked);
      disabled(path.startsAt, locked);
      disabled(path.endsAt, locked);
      disabled(path.timeZone, locked);
      disabled(path.privacy, locked);
      disabled(path.registrationPolicy, locked);

      validate(path.name, ({ value }) => failed(nameError(value())));
      validate(path.description, ({ value }) => failed(descriptionError(value())));
      validate(path.startsAt, ({ value, valueOf }) =>
        failed(
          startError(value(), valueOf(path.timeZone), this.status() === 'published' ? { now: this.now() } : undefined),
        ),
      );
      validate(path.endsAt, ({ value, valueOf }) =>
        failed(endError(value(), valueOf(path.startsAt), valueOf(path.timeZone))),
      );
    },
    { submission: { action: () => this.send(), onInvalid: focusFirstError } },
  );
  protected readonly shownError = shownError;

  private readonly range = computed(() => rangeOfValues(this.values()));
  protected readonly startHint = computed(() => {
    const range = this.range();
    if (range && this.status() !== 'ongoing' && range.from <= this.now()) {
      return 'Уже в прошлом: опубликовать не получится';
    }
    return range ? this.ownTime(range.from) : undefined;
  });
  protected readonly endHint = computed(() => {
    const range = this.range();
    return range ? this.ownTime(range.to) : undefined;
  });
  /** The offsets of the time zones are shown for the day of the event. */
  protected readonly zonesAt = linkedSignal(() => new Date(untracked(() => this.range()?.from ?? this.now())));

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');
  private readonly nameField = viewChild.required<TextInput>('name');

  constructor() {
    // The list of the time zones is slow to build, so it waits until the bar on the timeline is no longer dragged
    effect((onCleanup) => {
      const start = this.range()?.from;
      if (start !== undefined) {
        const timer = setTimeout(() => {
          this.zonesAt.update((shown) => (shown.getTime() === start ? shown : new Date(start)));
        }, ZONES_DELAY);
        onCleanup(() => {
          clearTimeout(timer);
        });
      }
    });
  }

  /** Saves the form that is being left, so `saved` is not emitted; `false` when there are errors in it. */
  submit(): Promise<boolean> {
    return submit(this.form, {
      action: async () => {
        await this.save()(this.values());
      },
      onInvalid: focusFirstError,
    });
  }

  /** On a phone the field would open the keyboard, so there the heading takes the focus. A locked field cannot take it. */
  focus(target: 'heading' | 'name'): void {
    const isName = target === 'name' && !this.form.name().disabled();
    (isName ? this.nameField().element : this.heading().nativeElement).focus();
  }

  /** A date typed in part has no value yet, so the browser finds this error, not the rules of the form. */
  protected dateError(field: FieldTree<string>): string | undefined {
    const hasError = field().touched() && field().errors().length > 0;
    return hasError ? (shownError(field) ?? 'Введите дату и время') : undefined;
  }

  protected reasonOf(field: FieldTree<unknown>): string | undefined {
    return field().disabledReasons()[0]?.message;
  }

  /** The time of the user, when their clocks do not show the same as the clocks at the place. */
  private ownTime(time: number): string | undefined {
    return toLocalTime(time, this.values().timeZone) === toLocalTime(time, browserTimeZone())
      ? undefined
      : `У вас ${dateTime(time, this.now())}`;
  }

  private async send(): Promise<undefined> {
    this.saved.emit(await this.save()(this.values()));
  }
}
