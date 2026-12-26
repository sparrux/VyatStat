import { DAY, YEAR } from '../time';
import { axisOf, levelOf } from './axis';

const at = (year: number, month: number, day: number, hour = 0) => new Date(year, month - 1, day, hour).getTime();
const texts = (labels: readonly { text: string }[]) => labels.map(({ text }) => text);

describe('Axis of the timeline', () => {
  it.each([
    [10 * YEAR, 'year'],
    [5 * YEAR, 'month'],
    [YEAR, 'week'],
    [84 * DAY, 'day'],
    [7 * DAY, 'hour'],
    [DAY, 'hour'],
  ])('chooses the divisions by the visible span', (span, level) => {
    expect(levelOf(span)).toBe(level);
  });

  it('names the days and the months above them', () => {
    const axis = axisOf({ start: at(2027, 1, 30), span: 8 * DAY }, 800);

    expect(texts(axis.lower)).toEqual(['сб 30', 'вс 31', 'пн 1', 'вт 2', 'ср 3', 'чт 4', 'пт 5', 'сб 6']);
    expect(texts(axis.upper)).toEqual(['январь 2027', 'февраль 2027']);
    expect(axis.weekends.map(({ x }) => Math.round(x))).toEqual([0, 100, 700]);
  });

  it('leaves out the days that do not fit, but not Mondays', () => {
    const axis = axisOf({ start: at(2027, 1, 1), span: 28 * DAY }, 400);

    expect(texts(axis.lower)).toEqual(['4', '11', '18', '25']);
  });

  it('leaves midnight to the name of the day', () => {
    const axis = axisOf({ start: at(2027, 1, 13), span: DAY }, 200);

    expect(texts(axis.lower)).toEqual(['6:00', '12:00', '18:00']);
    expect(texts(axis.upper)).toEqual(['ср, 13 января']);
  });

  it('keeps the name of a month that started behind the edge', () => {
    const [month] = axisOf({ start: at(2027, 1, 10), span: 14 * DAY }, 700).upper;

    expect(month.text).toBe('январь 2027');
    expect(month.x).toBeGreaterThanOrEqual(0);
  });

  it('draws one line where a day and a month start together', () => {
    const { lines } = axisOf({ start: at(2027, 1, 30), span: 8 * DAY }, 800);

    expect(lines.filter(({ time }) => time === at(2027, 2, 1))).toEqual([
      { time: at(2027, 2, 1), x: 200, major: true },
    ]);
  });
});
