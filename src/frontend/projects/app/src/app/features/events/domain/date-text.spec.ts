import { dateTimeRange, dayRange, daysText, durationText, timeLeft } from './date-text';
import { DAY, HOUR, MINUTE } from './time';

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

  it('writes the dates by the clocks of another place', () => {
    const range = { from: Date.UTC(2026, 11, 31, 20), to: Date.UTC(2026, 11, 31, 22) };

    expect(dateTimeRange(range, Date.UTC(2026, 11, 1), 'Asia/Yekaterinburg')).toBe('1 января 2027, 01:00 – 03:00');
  });

  it.each([
    [30 * MINUTE, '30 минут'],
    [HOUR, '1 час'],
    [2 * HOUR + 30 * MINUTE, '2 часа 30 минут'],
    [33 * HOUR, '2 дня'],
  ])('measures an event of %i ms', (duration, text) => {
    const from = at(2027, 1, 16, 9);

    expect(durationText({ from, to: from + duration })).toBe(text);
  });

  it('does not count the midnight at the end as one more day', () => {
    expect(durationText({ from: at(2027, 1, 16), to: at(2027, 1, 18) })).toBe('2 дня');
  });

  it.each([
    [at(2027, 1, 13, 0) + 10 * MINUTE, 'через 10 минут'],
    [at(2027, 1, 13, 18), 'через 18 часов'],
    [at(2027, 1, 14, 9), 'завтра'],
    [at(2027, 1, 18, 9), 'через 5 дней'],
    [at(2027, 6, 13), 'через 5 месяцев'],
  ])('tells how much time is left', (time, text) => {
    expect(timeLeft(time, now)).toBe(text);
  });
});
