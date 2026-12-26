import type { Option } from '../../utils/option';
import { placeNames } from './place-names';

const LOCALE = 'ru';

const zoneName = (timeZone: string, style: 'shortGeneric' | 'longOffset', at: Date) =>
  new Intl.DateTimeFormat(LOCALE, { timeZone, timeZoneName: style })
    .formatToParts(at)
    .find(({ type }) => type === 'timeZoneName')?.value ?? '';

/** Offset in minutes and its text: `GMT+05:30` is 330 and `UTC+5:30`. */
const offset = (timeZone: string, at: Date) => {
  const [, sign = '+', hours = '0', minutes = '00'] =
    /([+-])(\d+):(\d+)/.exec(zoneName(timeZone, 'longOffset', at)) ?? [];
  const total = (Number(hours) * 60 + Number(minutes)) * (sign === '-' ? -1 : 1);
  const text = total === 0 ? 'UTC' : `UTC${sign}${String(Number(hours))}${minutes === '00' ? '' : `:${minutes}`}`;
  return { total, text };
};

const listed: ReadonlySet<string> = new Set(Intl.supportedValuesOf('timeZone'));

/** `UTC` and old names such as `Asia/Calcutta` are valid, but the browser may leave them out of its list. */
export const isListed = (timeZone: string): boolean => listed.has(timeZone);

/** The name of a time zone and its offset at the moment: `Екатеринбург` and `UTC+5`. */
export function describeTimeZone(id: string, at: Date): { readonly name: string; readonly offset: string } {
  return { name: labelOf(id, at), offset: offset(id, at).text };
}

function labelOf(id: string, at: Date): string {
  const name = zoneName(id, 'shortGeneric', at);
  // Without a name of its own a zone is called by the offset, which says nothing about the place
  return placeNames[id] ?? (/^(GMT|UTC)/.test(name) ? id : name);
}

/** Every time zone of the browser and `extra` that it does not list. */
export function timeZoneOptions(at: Date, extra?: string): Option<string>[] {
  return [...listed, ...(extra && !isListed(extra) ? [extra] : [])]
    .map((id) => {
      const { total, text } = offset(id, at);
      return { value: id, label: labelOf(id, at), description: text, keywords: id, total };
    })
    .sort((a, b) => a.total - b.total || a.label.localeCompare(b.label, LOCALE))
    .map(({ value, label, description, keywords }) => ({ value, label, description, keywords }));
}
