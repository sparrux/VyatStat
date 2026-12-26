import { EventItem } from '../event-item';
import { HOUR } from '../time';
import { groupingScale, groupsOf, tracksOf } from './tracks';

const event = (id: string, start: number, end: number): EventItem => ({
  ...{ id, name: id, status: 'published', isPrivate: false, participates: false },
  ...{ startsAt: start * HOUR, endsAt: end * HOUR },
});
const ids = (lists: readonly (readonly EventItem[])[]) => lists.map((list) => list.map(({ id }) => id));

describe('Tracks', () => {
  it('put consecutive events on one track and parallel ones on different tracks', () => {
    const tracks = tracksOf([event('c', 3, 5), event('a', 0, 2), event('b', 1, 3), event('d', 4, 6)]);

    expect(ids(tracks)).toEqual([
      ['a', 'c'],
      ['b', 'd'],
    ]);
  });

  it('put an event right after another one on the same track', () => {
    expect(ids(tracksOf([event('a', 0, 2), event('b', 2, 3)]))).toEqual([['a', 'b']]);
  });
});

describe('Groups', () => {
  const track = [event('a', 0, 1), event('b', 2, 3), event('c', 10, 11)];

  it('join the events whose starts are too close on the screen', () => {
    // 40 pixels are 4 hours
    expect(ids(groupsOf(track, HOUR / 10))).toEqual([['a', 'b'], ['c']]);
  });

  it('split on a closer scale', () => {
    expect(ids(groupsOf(track, HOUR / 40))).toEqual([['a'], ['b'], ['c']]);
  });

  it('change in steps while the scale changes smoothly', () => {
    expect(groupingScale(1000)).toBe(1024);
    expect(groupingScale(1020)).toBe(1024);
    expect(groupingScale(1025)).toBeCloseTo(1024 * Math.SQRT2);
  });
});
