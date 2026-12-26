import {
  endError,
  EventValues,
  nameError,
  newEventValues,
  rangeOfValues,
  sameValues,
  startError,
} from './event-values';

const ZONE = 'Europe/Moscow';
const range = { from: Date.UTC(2027, 0, 10, 7), to: Date.UTC(2027, 0, 10, 15) };
const values: EventValues = { ...newEventValues(range, ZONE), name: 'Поход' };

describe('Values of the form', () => {
  it('takes the dates by the clocks of the place', () => {
    expect(values).toMatchObject({ startsAt: '2027-01-10T10:00', endsAt: '2027-01-10T18:00' });
    expect(rangeOfValues(values)).toEqual(range);
  });

  it('keeps the hours and moves the event in another time zone', () => {
    const moved = rangeOfValues({ ...values, timeZone: 'Asia/Yekaterinburg' });

    expect(moved?.from).toBe(Date.UTC(2027, 0, 10, 5));
  });

  it.each([{ endsAt: '' }, { endsAt: '2027-01-10T10:00' }, { startsAt: '0202-01-10T10:00' }])(
    'has no dates while they are not finished: %o',
    (changes) => {
      expect(rangeOfValues({ ...values, ...changes })).toBeNull();
    },
  );

  it('does not count spaces around the name as a change', () => {
    expect(sameValues(values, { ...values, name: ' Поход ' })).toBe(true);
    expect(sameValues(values, { ...values, privacy: 'private' })).toBe(false);
  });

  it.each([
    ['  ', 'Введите название'],
    [' аб ', 'Не меньше 3 символов'],
    ['а'.repeat(101), 'Не больше 100 символов'],
    ['а'.repeat(100), undefined],
  ])('checks the name "%s"', (name, error) => {
    expect(nameError(name)).toBe(error);
  });

  it('wants the start in the future only for a published event', () => {
    const now = range.from;

    expect(startError(values.startsAt, ZONE)).toBeUndefined();
    expect(startError(values.startsAt, ZONE, { now })).toBe('Начало должно быть в будущем');
    expect(startError(values.startsAt, ZONE, { now: now - 1 })).toBeUndefined();
  });

  it('wants the end after the start', () => {
    expect(endError(values.startsAt, values.startsAt, ZONE)).toBe('Должно быть позже начала');
    expect(endError(values.endsAt, '', ZONE)).toBeUndefined();
  });
});
