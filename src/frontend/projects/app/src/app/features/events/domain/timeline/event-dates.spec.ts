import { DAY, HOUR } from '../time';
import { datesFor, dragged, EventForm, intervalBetween, suggestedDates } from './event-dates';

const at = (day: number, hour = 0, minute = 0) => new Date(2027, 0, day, hour, minute).getTime();
const form: EventForm = { eventId: null, name: '', startsAt: at(10, 9, 30), endsAt: at(12, 18) };

describe('Dates of a new event', () => {
  it('take the usual hours in an interval of whole days', () => {
    // Drawn from right to left
    const interval = intervalBetween(at(12, 5), at(10, 20), 'day');

    expect(interval).toEqual({ from: at(10), to: at(13) });
    expect(datesFor(interval, 'day')).toEqual({ from: at(10, 10), to: at(12, 18) });
  });

  it('repeat an interval of hours', () => {
    const interval = intervalBetween(at(10, 14, 20), at(10, 16, 40), 'hour');

    expect(datesFor(interval, 'hour')).toEqual({ from: at(10, 14), to: at(10, 17) });
  });

  it('are not earlier than tomorrow without an interval', () => {
    expect(suggestedDates(at(1), at(13, 12))).toEqual({ from: at(14, 10), to: at(14, 18) });
    expect(suggestedDates(at(20, 3), at(13, 12))).toEqual({ from: at(20, 10), to: at(20, 18) });
  });
});

describe('Dragged event', () => {
  it('moves by whole days and keeps the time and the duration', () => {
    expect(dragged(form, 'whole', 1.7 * DAY, 'day')).toEqual({ ...form, startsAt: at(12, 9, 30), endsAt: at(14, 18) });
  });

  it('moves to whole hours while hours are visible', () => {
    expect(dragged(form, 'end', -1.4 * HOUR, 'hour')).toEqual({ ...form, endsAt: at(12, 17) });
  });

  it('always lasts at least an hour', () => {
    expect(dragged(form, 'start', 10 * DAY, 'day').startsAt).toBe(at(12, 17));
    expect(dragged(form, 'end', -10 * DAY, 'day').endsAt).toBe(at(10, 10, 30));
  });
});
