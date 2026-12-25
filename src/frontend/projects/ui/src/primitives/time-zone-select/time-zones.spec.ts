import { timeZoneOptions } from './time-zones';

const winter = new Date('2027-01-10T12:00Z');
const summer = new Date('2027-07-10T12:00Z');

const find = (id: string, at = winter) => timeZoneOptions(at, id).find(({ value }) => value === id);

describe('timeZoneOptions', () => {
  it.each([
    ['Europe/Moscow', 'UTC+3'],
    ['America/New_York', 'UTC-5'],
    ['Asia/Kathmandu', 'UTC+5:45'],
    ['America/St_Johns', 'UTC-3:30'],
    ['UTC', 'UTC'],
  ])('%s is described by its offset %s', (id, offset) => {
    expect(find(id)?.description).toBe(offset);
  });

  it('takes the offset of the given moment', () => {
    expect(find('Europe/Berlin', winter)?.description).toBe('UTC+1');
    expect(find('Europe/Berlin', summer)?.description).toBe('UTC+2');
  });

  it('names the place in Russian and keeps the id for the search', () => {
    expect(find('Asia/Yekaterinburg')).toMatchObject({ label: 'Екатеринбург', keywords: 'Asia/Yekaterinburg' });
  });

  it('goes from the west to the east', () => {
    const ids = timeZoneOptions(winter).map(({ value }) => value);

    expect(ids.indexOf('America/New_York')).toBeLessThan(ids.indexOf('Europe/Moscow'));
    expect(ids.indexOf('Europe/Moscow')).toBeLessThan(ids.indexOf('Asia/Yekaterinburg'));
  });

  it('adds only a zone that the browser does not list', () => {
    const listed = Intl.supportedValuesOf('timeZone');

    expect(timeZoneOptions(winter, listed[0])).toHaveLength(listed.length);
    expect(timeZoneOptions(winter, 'Etc/GMT-3')).toHaveLength(listed.length + (listed.includes('Etc/GMT-3') ? 0 : 1));
  });
});
