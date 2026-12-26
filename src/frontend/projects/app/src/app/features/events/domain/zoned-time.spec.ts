import { toLocalTime, toMoment } from './zoned-time';

// The clocks go forward on March 28, 2027 at 02:00 and back on October 31 at 03:00
const BERLIN = 'Europe/Berlin';

describe('Time at a place', () => {
  it.each([
    ['2027-01-10T18:00', 'Europe/Moscow', Date.UTC(2027, 0, 10, 15)],
    ['2027-01-10T00:30', 'Asia/Kolkata', Date.UTC(2027, 0, 9, 19)],
    ['2027-07-10T18:00', BERLIN, Date.UTC(2027, 6, 10, 16)],
    ['2027-03-28T03:00', BERLIN, Date.UTC(2027, 2, 28, 1)],
  ])('%s in %s is the same moment in both directions', (local, timeZone, moment) => {
    expect(toMoment(local, timeZone)).toBe(moment);
    expect(toLocalTime(moment, timeZone)).toBe(local);
  });

  it('has no moment for a time skipped by the clocks', () => {
    expect(toMoment('2027-03-28T02:30', BERLIN)).toBeNull();
  });

  it('takes the earlier moment of a time that happens twice', () => {
    expect(toMoment('2027-10-31T02:30', BERLIN)).toBe(Date.UTC(2027, 9, 31, 0, 30));
  });

  it('has no moment for an empty field', () => {
    expect(toMoment('', BERLIN)).toBeNull();
  });
});
