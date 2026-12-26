import { DAY, TimeRange, YEAR } from '../time';

export const MIN_SPAN = DAY;
export const MAX_SPAN = 10 * YEAR;

/** How far from the current moment the timeline can be moved. */
const PAST = 20 * YEAR;
const FUTURE = 15 * YEAR;

/** The visible part of the timeline: `span` milliseconds from the moment `start`. */
export interface View {
  readonly start: number;
  readonly span: number;
}

export const clamp = (value: number, min: number, max: number): number => Math.min(max, Math.max(min, value));

export const clampSpan = (span: number): number => clamp(span, MIN_SPAN, MAX_SPAN);

export function clampView({ start, span }: View, now: number): View {
  const allowed = clampSpan(span);
  return { span: allowed, start: clamp(start, now - PAST, now + FUTURE - allowed) };
}

export const rangeOf = ({ start, span }: View): TimeRange => ({ from: start, to: start + span });

/** The view with another span where `time` stands at the same share of the width: 0 is the left edge, 1 the right. */
export const viewAround = (time: number, share: number, span: number): View => ({ start: time - share * span, span });

/** The place on the scale slider: 0 is the farthest scale, 1 the closest. Equal steps change the scale equally. */
export const zoomOf = (span: number): number => 1 - Math.log(span / MIN_SPAN) / Math.log(MAX_SPAN / MIN_SPAN);

export const spanOf = (zoom: number): number => MIN_SPAN * (MAX_SPAN / MIN_SPAN) ** (1 - zoom);
