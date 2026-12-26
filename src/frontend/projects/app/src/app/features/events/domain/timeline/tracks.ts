import { EventItem } from '../event-item';

/** The height of a bar and its smallest width, a circle. */
export const BAR = 34;
/** Closer than this the starts of two events do not fit next to each other. */
const SLOT = BAR + 6;

/** Neighbouring events of one track; more than one is drawn as a group with a number. */
export type EventGroup = readonly [EventItem, ...EventItem[]];

/**
 * Puts events that happen at the same time on different tracks. It depends only on time, not on the scale, so an event
 * does not jump to another track while the timeline is zoomed.
 */
export function tracksOf(events: readonly EventItem[]): EventItem[][] {
  const tracks: EventItem[][] = [];
  const sorted = [...events].sort((a, b) => a.startsAt - b.startsAt || b.endsAt - a.endsAt || (a.id < b.id ? -1 : 1));
  for (const event of sorted) {
    const free = tracks.find((track) => (track.at(-1)?.endsAt ?? 0) <= event.startsAt);
    if (free) {
      free.push(event);
    } else {
      tracks.push([event]);
    }
  }
  return tracks;
}

/** Rounds the scale up to half of an octave: the groups change in steps and do not flicker during a smooth zoom. */
export const groupingScale = (millisecondsPerPixel: number): number =>
  2 ** (Math.ceil(Math.log2(millisecondsPerPixel) * 2) / 2);

export function groupsOf(track: readonly EventItem[], millisecondsPerPixel: number): EventGroup[] {
  const groups: [EventItem, ...EventItem[]][] = [];
  for (const event of track) {
    const group = groups.at(-1);
    if (group && event.startsAt < group[0].startsAt + SLOT * millisecondsPerPixel) {
      group.push(event);
    } else {
      groups.push([event]);
    }
  }
  return groups;
}
