import { DAY, HOUR, TimeRange, TimeUnit, unitsIn, YEAR } from '../time';
import { rangeOf, View } from './view';

/** The unit of the divisions. It follows from the visible span. */
export type Level = TimeUnit;

export function levelOf(span: number): Level {
  if (span > 5 * YEAR) return 'year';
  if (span > YEAR) return 'month';
  if (span > 12 * 7 * DAY) return 'week';
  if (span > 7 * DAY) return 'day';
  return 'hour';
}

export interface AxisLine {
  readonly time: number;
  readonly x: number;
  /** The border of a larger unit, such as a month between days. */
  readonly major: boolean;
}

export interface AxisLabel {
  readonly time: number;
  readonly x: number;
  readonly text: string;
}

export interface Axis {
  readonly level: Level;
  readonly lines: readonly AxisLine[];
  /** Larger units; a label stays visible while a part of its unit is. `x` is its left edge. */
  readonly upper: readonly AxisLabel[];
  /** The divisions. `x` is the middle of the label. */
  readonly lower: readonly AxisLabel[];
  readonly weekends: readonly { readonly time: number; readonly x: number; readonly width: number }[];
}

const LARGER: Readonly<Record<Level, TimeUnit | null>> = {
  year: null,
  month: 'year',
  week: 'month',
  day: 'month',
  hour: 'day',
};
const LENGTH: Readonly<Record<Level, number>> = {
  year: YEAR,
  month: YEAR / 12,
  week: 7 * DAY,
  day: DAY,
  hour: HOUR,
};

// Widths in pixels
const HOUR_LABEL = 44;
const MONTH_LABEL = 34;
const WEEK_LABEL = 26;
const DAY_LABEL = 22;
const WEEKDAY_LABEL = 46;
const MIN_LINE_GAP = 5;
const LETTER = 8.2;
const LABEL_PADDING = 6;

const format = (options: Intl.DateTimeFormatOptions) => {
  const formatter = new Intl.DateTimeFormat('ru', options);
  return (time: number) => formatter.format(time).replace('.', '');
};
const month = format({ month: 'long' });
const shortMonth = format({ month: 'short' });
const weekday = format({ weekday: 'short' });
const fullDay = format({ weekday: 'short', day: 'numeric', month: 'long' });
const dayOfMonth = (time: number) => String(new Date(time).getDate());
const year = (time: number) => String(new Date(time).getFullYear());

/** The first step whose labels do not touch each other. */
const stepFor = (steps: readonly number[], unitWidth: number, labelWidth: number, otherwise: number) =>
  steps.find((step) => unitWidth * step >= labelWidth) ?? otherwise;

function lowerText(level: Level, time: number, unitWidth: number): string {
  const date = new Date(time);
  switch (level) {
    case 'year':
      return year(time);
    case 'month':
      return date.getMonth() % stepFor([1, 3, 6], unitWidth, MONTH_LABEL, 12) === 0 ? shortMonth(time) : '';
    case 'week':
      return Math.round(time / (7 * DAY)) % stepFor([1, 2, 4], unitWidth, WEEK_LABEL, 8) === 0 ? dayOfMonth(time) : '';
    case 'day':
      if (unitWidth >= WEEKDAY_LABEL) return `${weekday(time)} ${dayOfMonth(time)}`;
      return unitWidth >= DAY_LABEL || date.getDay() === 1 ? dayOfMonth(time) : '';
    case 'hour':
      // Midnight is named by the day above it
      return date.getHours() === 0 ? '' : `${String(date.getHours())}:00`;
  }
}

function upperText(unit: TimeUnit, time: number, width: number): string {
  const [full, short] =
    unit === 'year'
      ? [year(time), year(time)]
      : unit === 'month'
        ? [`${month(time)} ${year(time)}`, shortMonth(time)]
        : [fullDay(time), `${weekday(time)} ${dayOfMonth(time)}`];
  return textWidth(full) <= width ? full : textWidth(short) <= width ? short : '';
}

const textWidth = (text: string) => text.length * LETTER + 2 * LABEL_PADDING;

/** Everything drawn on the strip with the dates and behind the events. */
export function axisOf(view: View, width: number): Axis {
  const level = levelOf(view.span);
  const range = rangeOf(view);
  const xOf = (time: number) => ((time - view.start) / view.span) * width;
  const place = ({ from, to }: TimeRange) => ({ time: from, x: xOf(from), width: xOf(to) - xOf(from) });

  const unitWidth = (LENGTH[level] / view.span) * width;
  const step = level === 'hour' ? stepFor([1, 2, 3, 6, 12], unitWidth, HOUR_LABEL, 24) : 1;
  const units = unitsIn(range, level, step).map(place);

  const largerUnit = LARGER[level];
  const larger = largerUnit ? unitsIn(range, largerUnit).map(place) : [];
  const borders = new Set(larger.map(({ time }) => time));

  // The start of a unit names an hour and a week, the other labels stand in the middle of the unit
  const atStart = level === 'hour' || level === 'week';

  return {
    level,
    lines: [
      ...units
        .filter(({ time }) => unitWidth * step >= MIN_LINE_GAP && !borders.has(time))
        .map(({ time, x }) => ({ time, x, major: false })),
      ...larger.map(({ time, x }) => ({ time, x, major: true })),
    ],
    lower: units
      .map((unit) => ({
        time: unit.time,
        x: atStart ? unit.x : unit.x + unit.width / 2,
        text: lowerText(level, unit.time, unitWidth),
      }))
      .filter(({ text }) => text !== ''),
    upper: larger
      .map((unit) => {
        const text = upperText(largerUnit ?? 'year', unit.time, unit.width);
        const x = Math.min(Math.max(unit.x, 0), unit.x + unit.width - textWidth(text)) + LABEL_PADDING;
        return { time: unit.time, x, text };
      })
      .filter(({ text }) => text !== ''),
    weekends: level === 'day' ? units.filter(({ time }) => new Date(time).getDay() % 6 === 0) : [],
  };
}
