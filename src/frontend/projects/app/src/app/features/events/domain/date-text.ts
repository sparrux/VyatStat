import { DAY, HOUR, MINUTE, startOf, TimeRange } from './time';
import { browserTimeZone, toLocalTime } from './zoned-time';

/** Without a time zone the text is for the clocks of the browser. */
const format = (options: Intl.DateTimeFormatOptions) => {
  const formatters = new Map<string | undefined, Intl.DateTimeFormat>();
  return (time: number, timeZone?: string) => {
    let formatter = formatters.get(timeZone);
    if (!formatter) {
      formatter = new Intl.DateTimeFormat('ru', { ...options, timeZone });
      formatters.set(timeZone, formatter);
    }
    return formatter.format(time);
  };
};

const dayAndMonth = format({ day: 'numeric', month: 'long' });
const shortDay = format({ day: 'numeric', month: 'short' });
const clock = format({ hour: '2-digit', minute: '2-digit' });

const yearOf = (time: number, timeZone?: string) =>
  timeZone ? Number(toLocalTime(time, timeZone).slice(0, 4)) : new Date(time).getFullYear();
/** The number of the calendar day: the difference of two numbers is how many midnights are between the moments. */
const dayNumber = (time: number, timeZone = browserTimeZone()) =>
  Date.parse(toLocalTime(time, timeZone).slice(0, 10)) / DAY;
const isSameDay = (a: number, b: number, timeZone?: string) =>
  timeZone ? dayNumber(a, timeZone) === dayNumber(b, timeZone) : startOf(a, 'day') === startOf(b, 'day');

/** The year is written only when it is not the current one, and once if both dates are in it. */
const years = ({ from, to }: TimeRange, now: number, timeZone?: string) => {
  const [first, last, current] = [from, to, now].map((time) => yearOf(time, timeZone));
  const same = first === last;
  return {
    start: same ? '' : ` ${String(first)}`,
    end: same && last === current ? '' : ` ${String(last)}`,
  };
};

/** `10 января, 18:00 – 20:00` or `10 января, 09:00 – 12 января, 18:00`. */
export function dateTimeRange(range: TimeRange, now: number, timeZone?: string): string {
  const { from, to } = range;
  const { start, end } = years(range, now, timeZone);
  const [firstDay, lastDay] = [dayAndMonth(from, timeZone), dayAndMonth(to, timeZone)];
  const [firstTime, lastTime] = [clock(from, timeZone), clock(to, timeZone)];
  return isSameDay(from, to, timeZone)
    ? `${firstDay}${end}, ${firstTime} – ${lastTime}`
    : `${firstDay}${start}, ${firstTime} – ${lastDay}${end}, ${lastTime}`;
}

/** `10 января, 18:00`. */
export const dateTime = (time: number, now: number): string =>
  `${dayAndMonth(time)}${years({ from: time, to: time }, now).end}, ${clock(time)}`;

/** `10 января – 12 января`, or `10 янв. – 12 янв.` when short; the moment `to` itself is not in the range. */
export function dayRange({ from, to }: TimeRange, now: number, length: 'long' | 'short' = 'long'): string {
  const range = { from, to: to - 1 };
  const day = length === 'long' ? dayAndMonth : shortDay;
  const { start, end } = years(range, now);
  return isSameDay(range.from, range.to) ? `${day(from)}${end}` : `${day(from)}${start} – ${day(range.to)}${end}`;
}

const plural = new Intl.PluralRules('ru');

/** `1 участник`, `2 участника`, `5 участников`. */
export const counted = (count: number, one: string, few: string, many: string): string => {
  const words: Partial<Record<Intl.LDMLPluralRule, string>> = { one, few };
  return `${String(count)} ${words[plural.select(count)] ?? many}`;
};
const days = (count: number) => counted(count, 'день', 'дня', 'дней');

export const daysText = (duration: number): string => days(Math.max(1, Math.round(duration / DAY)));

/** Hours and minutes when shorter than a day, otherwise the calendar days: from Saturday till Sunday is two days. */
export function durationText({ from, to }: TimeRange, timeZone?: string): string {
  if (to - from >= DAY) {
    return days(dayNumber(to - 1, timeZone) - dayNumber(from, timeZone) + 1);
  }
  const minutes = Math.round((to - from) / MINUTE);
  const [hours, rest] = [Math.floor(minutes / 60), minutes % 60];
  return [
    hours > 0 && counted(hours, 'час', 'часа', 'часов'),
    (rest > 0 || hours === 0) && counted(rest, 'минута', 'минуты', 'минут'),
  ]
    .filter(Boolean)
    .join(' ');
}

const relative = new Intl.RelativeTimeFormat('ru', { numeric: 'auto' });

/** `через 2 часа`, `завтра`, `через 5 дней`, `через 3 месяца`. */
export function timeLeft(time: number, now: number): string {
  const left = Math.max(0, time - now);
  const midnights = dayNumber(time) - dayNumber(now);
  if (midnights === 0 || left < 6 * HOUR) {
    const minutes = Math.max(1, Math.ceil(left / MINUTE));
    return minutes < 60 ? relative.format(minutes, 'minute') : relative.format(Math.round(minutes / 60), 'hour');
  }
  return midnights < 60 ? relative.format(midnights, 'day') : relative.format(Math.round(midnights / 30.4), 'month');
}
