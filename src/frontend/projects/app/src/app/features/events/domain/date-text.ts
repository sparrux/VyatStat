import { DAY, startOf, TimeRange } from './time';

const format = (options: Intl.DateTimeFormatOptions) => {
  const formatter = new Intl.DateTimeFormat('ru', options);
  return (time: number) => formatter.format(time);
};

const dayAndMonth = format({ day: 'numeric', month: 'long' });
const shortDay = format({ day: 'numeric', month: 'short' });
const clock = format({ hour: '2-digit', minute: '2-digit' });

const yearOf = (time: number) => new Date(time).getFullYear();
const isSameDay = (a: number, b: number) => startOf(a, 'day') === startOf(b, 'day');

/** The year is written only when it is not the current one, and once if both dates are in it. */
const years = ({ from, to }: TimeRange, now: number) => {
  const text = (time: number) => (yearOf(time) === yearOf(now) ? '' : ` ${String(yearOf(time))}`);
  const same = yearOf(from) === yearOf(to);
  return { start: same ? '' : ` ${String(yearOf(from))}`, end: same ? text(to) : ` ${String(yearOf(to))}` };
};

/** `10 января, 18:00 – 20:00` or `10 января, 09:00 – 12 января, 18:00`. */
export function dateTimeRange(range: TimeRange, now: number): string {
  const { from, to } = range;
  const { start, end } = years(range, now);
  return isSameDay(from, to)
    ? `${dayAndMonth(from)}${end}, ${clock(from)} – ${clock(to)}`
    : `${dayAndMonth(from)}${start}, ${clock(from)} – ${dayAndMonth(to)}${end}, ${clock(to)}`;
}

/** `10 января – 12 января`, or `10 янв. – 12 янв.` when short; the moment `to` itself is not in the range. */
export function dayRange({ from, to }: TimeRange, now: number, length: 'long' | 'short' = 'long'): string {
  const range = { from, to: to - 1 };
  const day = length === 'long' ? dayAndMonth : shortDay;
  const { start, end } = years(range, now);
  return isSameDay(range.from, range.to) ? `${day(from)}${end}` : `${day(from)}${start} – ${day(range.to)}${end}`;
}

const plural = new Intl.PluralRules('ru');

export function daysText(duration: number): string {
  const count = Math.max(1, Math.round(duration / DAY));
  const words: Partial<Record<Intl.LDMLPluralRule, string>> = { one: 'день', few: 'дня' };
  return `${String(count)} ${words[plural.select(count)] ?? 'дней'}`;
}
