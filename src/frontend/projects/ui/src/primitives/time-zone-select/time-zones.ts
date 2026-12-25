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

/** Every time zone of the browser and `current`, which may be an old name that the browser does not list. */
export function timeZoneOptions(at: Date, current?: string): Option<string>[] {
  return [...new Set([...Intl.supportedValuesOf('timeZone'), ...(current ? [current] : [])])]
    .map((id) => {
      const { total, text } = offset(id, at);
      const name = zoneName(id, 'shortGeneric', at);
      // Without a name of its own a zone is called by the offset, which says nothing about the place
      const label = placeNames[id] ?? (/^(GMT|UTC)/.test(name) ? id : name);
      return { value: id, label, description: text, keywords: id, total };
    })
    .sort((a, b) => a.total - b.total || a.label.localeCompare(b.label, LOCALE))
    .map(({ value, label, description, keywords }) => ({ value, label, description, keywords }));
}
