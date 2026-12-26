import { EventDetails, EventPrivacy, RegistrationPolicy } from './event-details';
import { EventStatus } from './event-item';
import { TimeRange } from './time';
import { browserTimeZone, LocalTime, toLocalTime, toMoment } from './zoned-time';

/** What the user fills in in the form. The times are the ones at the place of the event. */
export interface EventValues {
  readonly name: string;
  readonly description: string;
  readonly startsAt: LocalTime;
  readonly endsAt: LocalTime;
  readonly timeZone: string;
  readonly privacy: EventPrivacy;
  readonly registrationPolicy: RegistrationPolicy;
}

/** The id of the saved event, or why the server has not saved it. */
export type SaveResult =
  | { readonly status: 'saved'; readonly id: string }
  | {
      readonly status: 'refused';
      /** The errors under the fields. */
      readonly fields: Partial<Readonly<Record<keyof EventValues, string>>>;
      /** The error under the button; `null` when the fields or the message about the connection tell everything. */
      readonly text: string | null;
    };

export const newEventValues = (range: TimeRange, timeZone = browserTimeZone()): EventValues => ({
  name: '',
  description: '',
  ...localDates(range, timeZone),
  timeZone,
  privacy: 'public',
  registrationPolicy: 'manual',
});

export const valuesOf = (event: EventDetails): EventValues => ({
  name: event.name,
  description: event.description,
  ...localDates({ from: event.startsAt, to: event.endsAt }, event.timeZone),
  timeZone: event.timeZone,
  privacy: event.isPrivate ? 'private' : 'public',
  registrationPolicy: event.registrationPolicy,
});

export const localDates = ({ from, to }: TimeRange, timeZone: string): Pick<EventValues, 'startsAt' | 'endsAt'> => ({
  startsAt: toLocalTime(from, timeZone),
  endsAt: toLocalTime(to, timeZone),
});

/** The dates of the event, or `null` while they are not filled in correctly. */
export function rangeOfValues({ startsAt, endsAt, timeZone }: EventValues): TimeRange | null {
  if (startError(startsAt, timeZone) ?? endError(endsAt, startsAt, timeZone)) {
    return null;
  }
  const [from, to] = [toMoment(startsAt, timeZone), toMoment(endsAt, timeZone)];
  return from !== null && to !== null ? { from, to } : null;
}

/** Spaces at the ends do not count: the texts are saved without them. */
export const sameValues = (a: EventValues, b: EventValues): boolean =>
  a.name.trim() === b.name.trim() &&
  a.description.trim() === b.description.trim() &&
  a.startsAt === b.startsAt &&
  a.endsAt === b.endsAt &&
  a.timeZone === b.timeZone &&
  a.privacy === b.privacy &&
  a.registrationPolicy === b.registrationPolicy;

// The rules of the fields (USE_CASES), the same as on the server. An error takes one line under a field.

const MAX_DESCRIPTION = 10_000;

export function nameError(value: string): string | undefined {
  const { length } = value.trim();
  if (length === 0) {
    return 'Введите название';
  }
  if (length < 3) {
    return 'Не меньше 3 символов';
  }
  return length > 100 ? 'Не больше 100 символов' : undefined;
}

export const descriptionError = (value: string): string | undefined =>
  value.trim().length > MAX_DESCRIPTION
    ? `Не больше 10 000 символов, сейчас ${String(value.trim().length)}`
    : undefined;

function timeError(local: LocalTime, timeZone: string): string | undefined {
  if (!local) {
    return 'Введите дату и время';
  }
  // While the year is being typed the field has the years 0002, 0020 and 0202
  const year = Number(local.split('-')[0]);
  if (year < 2000 || year > 2100) {
    return 'Проверьте год';
  }
  return toMoment(local, timeZone) === null ? 'Этого времени нет: часы переводят вперёд' : undefined;
}

export function startError(
  startsAt: LocalTime,
  timeZone: string,
  published?: { readonly now: number },
): string | undefined {
  const error = timeError(startsAt, timeZone);
  if (error || !published) {
    return error;
  }
  return (toMoment(startsAt, timeZone) ?? 0) <= published.now ? 'Начало должно быть в будущем' : undefined;
}

export function endError(endsAt: LocalTime, startsAt: LocalTime, timeZone: string): string | undefined {
  const error = timeError(endsAt, timeZone);
  if (error || timeError(startsAt, timeZone)) {
    return error;
  }
  return (toMoment(endsAt, timeZone) ?? 0) <= (toMoment(startsAt, timeZone) ?? 0)
    ? 'Должно быть позже начала'
    : undefined;
}

/** Why the fields, except for the description, are locked; `null` is the status of a new event. */
export const lockReason = (status: EventStatus | null): string | undefined =>
  status === 'ongoing' ? 'Мероприятие уже идёт' : undefined;
