import { DAY, YEAR } from '../time';
import { clampView, MAX_SPAN, MIN_SPAN, spanOf, viewAround, zoomOf } from './view';

const now = new Date(2027, 0, 13).getTime();

describe('View of the timeline', () => {
  it('is never closer than a day and farther than ten years', () => {
    expect(clampView({ start: now, span: DAY / 2 }, now).span).toBe(DAY);
    expect(clampView({ start: now, span: 50 * YEAR }, now).span).toBe(10 * YEAR);
  });

  it('does not go away from the current moment without end', () => {
    const { start } = clampView({ start: now - 100 * YEAR, span: DAY }, now);

    expect(start).toBe(now - 20 * YEAR);
  });

  it('keeps the moment in its place on another scale', () => {
    expect(viewAround(now, 0.25, 8 * DAY).start).toBe(now - 2 * DAY);
  });

  it('puts the borders of the scale on the edges of the slider', () => {
    expect(zoomOf(MAX_SPAN)).toBeCloseTo(0);
    expect(zoomOf(MIN_SPAN)).toBeCloseTo(1);
    expect(spanOf(zoomOf(45 * DAY))).toBeCloseTo(45 * DAY, 0);
  });
});
