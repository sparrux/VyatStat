export const MINUTE = 60_000;
export const HOUR = 3_600_000;
export const DAY = 24 * HOUR;
export const YEAR = 365.25 * DAY;

export interface TimeRange {
  readonly from: number;
  readonly to: number;
}

export type TimeUnit = 'hour' | 'day' | 'week' | 'month' | 'year';

/** The start of the unit in the time zone of the browser. `step` joins several hours: with 6 they are 0, 6, 12, 18. */
export function startOf(time: number, unit: TimeUnit, step = 1): number {
  const date = new Date(time);
  if (unit === 'hour') {
    return date.setHours(Math.floor(date.getHours() / step) * step, 0, 0, 0);
  }
  date.setHours(0, 0, 0, 0);
  if (unit === 'week') {
    const daysAfterMonday = (date.getDay() + 6) % 7;
    date.setDate(date.getDate() - daysAfterMonday);
  } else if (unit === 'month') {
    date.setDate(1);
  } else if (unit === 'year') {
    date.setMonth(0, 1);
  }
  return date.getTime();
}

/** Calendar units, not a fixed number of milliseconds: a day may last 23 or 25 hours. */
export function addUnits(time: number, unit: TimeUnit, count: number): number {
  const date = new Date(time);
  switch (unit) {
    case 'hour':
      return date.setHours(date.getHours() + count);
    case 'day':
      return date.setDate(date.getDate() + count);
    case 'week':
      return date.setDate(date.getDate() + 7 * count);
    case 'month':
      return date.setMonth(date.getMonth() + count);
    case 'year':
      return date.setFullYear(date.getFullYear() + count);
  }
}

/** The units that the range touches, including the ones cut by its borders. */
export function unitsIn({ from, to }: TimeRange, unit: TimeUnit, step = 1): TimeRange[] {
  const units: TimeRange[] = [];
  for (let start = startOf(from, unit, step); start < to;) {
    const end = addUnits(start, unit, step);
    units.push({ from: start, to: end });
    start = end;
  }
  return units;
}
