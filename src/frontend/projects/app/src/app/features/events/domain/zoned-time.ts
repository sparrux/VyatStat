import { DAY, MINUTE } from './time';

/** A date and time without an offset, as the clocks at some place show it and as a field takes it: `2027-01-10T18:00`. */
export type LocalTime = string;

const formatters = new Map<string, Intl.DateTimeFormat>();

function formatterOf(timeZone: string): Intl.DateTimeFormat {
  let formatter = formatters.get(timeZone);
  if (!formatter) {
    formatter = new Intl.DateTimeFormat('en', {
      ...{ timeZone, hourCycle: 'h23', year: 'numeric', month: '2-digit', day: '2-digit' },
      ...{ hour: '2-digit', minute: '2-digit' },
    });
    formatters.set(timeZone, formatter);
  }
  return formatter;
}

export const browserTimeZone = (): string => new Intl.DateTimeFormat().resolvedOptions().timeZone;

export function toLocalTime(time: number, timeZone: string): LocalTime {
  const parts: Partial<Record<Intl.DateTimeFormatPartTypes, string>> = {};
  for (const { type, value } of formatterOf(timeZone).formatToParts(time)) {
    parts[type] = value;
  }
  const { year = '', month = '', day = '', hour = '', minute = '' } = parts;
  return `${year.padStart(4, '0')}-${month}-${day}T${hour}:${minute}`;
}

/**
 * The moment when the clocks at the place show this time. `null` if they never do: the time is skipped when the clocks
 * go forward. A time that happens twice is the earlier moment. The server does the same (ADR-019).
 */
export function toMoment(local: LocalTime, timeZone: string): number | null {
  const asUtc = Date.parse(`${local}Z`);
  if (Number.isNaN(asUtc)) {
    return null;
  }
  // The offsets a day before and a day after are the ones on both sides of a change of the clocks
  const offsetAt = (time: number) => Date.parse(`${toLocalTime(time, timeZone)}Z`) - Math.floor(time / MINUTE) * MINUTE;
  const moments = [asUtc - DAY, asUtc + DAY]
    .map((near) => asUtc - offsetAt(near))
    .filter((moment) => toLocalTime(moment, timeZone) === local.slice(0, 16));
  return moments.length > 0 ? Math.min(...moments) : null;
}
