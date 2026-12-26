import { dateTimeRange, dayRange, daysText } from './date-text';
import { DAY } from './time';

const at = (year: number, month: number, day: number, hour = 0) => new Date(year, month - 1, day, hour).getTime();
const now = at(2027, 1, 13);

describe('Text of dates', () => {
  it.each([
    [at(2027, 1, 10, 18), at(2027, 1, 10, 20), '10 января, 18:00 – 20:00'],
    [at(2027, 1, 10, 9), at(2027, 1, 12, 18), '10 января, 09:00 – 12 января, 18:00'],
    [at(2026, 5, 1, 9), at(2026, 5, 2, 18), '1 мая, 09:00 – 2 мая 2026, 18:00'],
    [at(2026, 12, 31, 9), at(2027, 1, 2, 18), '31 декабря 2026, 09:00 – 2 января 2027, 18:00'],
  ])('writes the year of an event only when it is needed', (from, to, text) => {
    expect(dateTimeRange({ from, to }, now)).toBe(text);
  });

  it('does not count the end of whole days as one more day', () => {
    expect(dayRange({ from: at(2027, 1, 18), to: at(2027, 1, 19) }, now)).toBe('18 января');
    expect(dayRange({ from: at(2027, 1, 18), to: at(2027, 1, 21) }, now)).toBe('18 января – 20 января');
  });

  it('shortens the months', () => {
    expect(dayRange({ from: at(2026, 12, 8), to: at(2027, 1, 23) }, now, 'short')).toBe('8 дек. 2026 – 22 янв. 2027');
  });

  it.each([
    [1, '1 день'],
    [3, '3 дня'],
    [11, '11 дней'],
    [21, '21 день'],
  ])('declines %i days', (count, text) => {
    expect(daysText(count * DAY)).toBe(text);
  });
});
