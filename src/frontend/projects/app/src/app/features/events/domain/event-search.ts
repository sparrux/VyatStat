import { dayRange } from './date-text';
import { EventItem } from './event-item';
import { addUnits } from './time';

/** All events, the ones where the user is a member, or the ones where their application waits for a decision. */
export type Involvement = 'all' | 'member' | 'applied';
export type EventOrder = 'newest' | 'oldest' | 'created-last' | 'created-first';

export interface SearchConditions {
  readonly text: string;
  readonly involvement: Involvement;
  /** Dates as `2027-01-31`, both are included; an empty string means that there is no border. */
  readonly from: string;
  readonly to: string;
  readonly order: EventOrder;
}

/** An event in the list of the search. */
export interface FoundEvent extends EventItem {
  readonly registrationIsOpen: boolean;
  readonly memberCount: number;
}

export const noConditions: SearchConditions = { text: '', involvement: 'all', from: '', to: '', order: 'newest' };

export const involvementNames: Readonly<Record<Involvement, string>> = {
  all: 'Все',
  member: 'Мои',
  applied: 'Мои заявки',
};

export const orderNames: Readonly<Record<EventOrder, string>> = {
  newest: 'Сначала новые',
  oldest: 'Сначала старые',
  'created-last': 'Недавно созданные',
  'created-first': 'Давно созданные',
};

/** The moments between which the events are looked for: the last day is included as a whole. */
export function periodOf({ from, to }: SearchConditions): { readonly from: number | null; readonly to: number | null } {
  const startOf = (date: string) => new Date(`${date}T00:00`).getTime();
  return { from: from ? startOf(from) : null, to: to ? addUnits(startOf(to), 'day', 1) : null };
}

/** An event that only goes on in the period is in it too. */
export function isInPeriod(conditions: SearchConditions): (event: EventItem) => boolean {
  const { from, to } = periodOf(conditions);
  return ({ startsAt, endsAt }) => (from === null || endsAt > from) && (to === null || startsAt < to);
}

/** While the year is being typed the field has the years 0002 and 0020; it also takes the ones with six digits. */
const isDate = (date: string): boolean => date === '' || /^[1-9]\d{3}-/.test(date);

export const datesAreValid = ({ from, to }: SearchConditions): boolean =>
  isDate(from) && isDate(to) && (!from || !to || from <= to);

/** Whether some events may be left out, so the timeline has to show which ones are found. */
export const isNarrowed = ({ text, involvement, from, to }: SearchConditions): boolean =>
  text.trim() !== '' || involvement !== 'all' || from !== '' || to !== '';

/** Whether the conditions behind the button of the settings are not the usual ones. */
export const hasOwnSettings = ({ from, to, order }: SearchConditions): boolean =>
  from !== '' || to !== '' || order !== noConditions.order;

/** The conditions besides the text, for example `Мои, с 10 янв.`; empty when there are none. */
export function conditionsText(conditions: SearchConditions, now: number): string {
  const { involvement } = conditions;
  const { from, to } = periodOf(conditions);
  const dates =
    from !== null && to !== null
      ? dayRange({ from, to }, now, 'short')
      : from !== null
        ? `с ${dayRange({ from, to: from + 1 }, now, 'short')}`
        : to !== null
          ? `по ${dayRange({ from: to - 1, to }, now, 'short')}`
          : '';
  return [involvement === 'all' ? '' : involvementNames[involvement], dates].filter(Boolean).join(', ');
}
