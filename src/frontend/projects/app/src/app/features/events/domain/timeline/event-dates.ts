import { dateTimeRange, dayRange } from '../date-text';
import { addUnits, DAY, HOUR, startOf, TimeRange, TimeUnit } from '../time';
import { Level } from './axis';

/** The event that is open in the form: its bar can be moved and stretched, unless its dates are locked. */
export interface FormEvent {
  /** `null` while the event is being created. */
  readonly eventId: string | null;
  readonly name: string;
  readonly startsAt: number;
  readonly endsAt: number;
  readonly locked?: boolean;
}

/** What is dragged: the whole bar or one of its edges. */
export type BarPart = 'whole' | 'start' | 'end';

const FIRST_HOUR = 10;
const LAST_HOUR = 18;
const MIN_DURATION = HOUR;

const snapUnit = (level: Level): TimeUnit => (level === 'hour' ? 'hour' : level === 'year' ? 'month' : 'day');

const atHour = (time: number, hour: number) => new Date(time).setHours(hour, 0, 0, 0);

/** Whole hours, days or months between two points of the strip with the dates, in any order. */
export function intervalBetween(a: number, b: number, level: Level): TimeRange {
  const unit = snapUnit(level);
  return {
    from: startOf(Math.min(a, b), unit),
    to: addUnits(startOf(Math.max(a, b), unit), unit, 1),
  };
}

export const intervalText = (interval: TimeRange, level: Level, now: number): string =>
  level === 'hour' ? dateTimeRange(interval, now) : dayRange(interval, now);

/** The dates of a new event for the interval: whole days get the usual hours. */
export const datesFor = ({ from, to }: TimeRange, level: Level): TimeRange =>
  level === 'hour' ? { from, to } : { from: atHour(from, FIRST_HOUR), to: atHour(to - 1, LAST_HOUR) };

/** The dates of a new event without an interval: one day near `time`, but not earlier than tomorrow. */
export function suggestedDates(time: number, now: number): TimeRange {
  const day = Math.max(startOf(time, 'day'), addUnits(startOf(now, 'day'), 'day', 1));
  return { from: atHour(day, FIRST_HOUR), to: atHour(day, LAST_HOUR) };
}

/** By whole hours while hours are visible, otherwise by whole days with the same time of the day. */
function shift(time: number, delta: number, level: Level): number {
  return level === 'hour' ? startOf(time + delta + HOUR / 2, 'hour') : addUnits(time, 'day', Math.round(delta / DAY));
}

export function dragged(form: FormEvent, part: BarPart, delta: number, level: Level): FormEvent {
  const { startsAt, endsAt } = form;
  switch (part) {
    case 'whole': {
      const moved = shift(startsAt, delta, level);
      return { ...form, startsAt: moved, endsAt: moved + (endsAt - startsAt) };
    }
    case 'start':
      return { ...form, startsAt: Math.min(shift(startsAt, delta, level), endsAt - MIN_DURATION) };
    case 'end':
      return { ...form, endsAt: Math.max(shift(endsAt, delta, level), startsAt + MIN_DURATION) };
  }
}
