import {
  conditionsText,
  datesAreValid,
  hasOwnSettings,
  isNarrowed,
  noConditions,
  periodOf,
  SearchConditions,
} from './event-search';

const now = new Date(2027, 0, 15).getTime();
const having = (changes: Partial<SearchConditions>): SearchConditions => ({ ...noConditions, ...changes });

describe('the conditions of the search', () => {
  it('include the last day as a whole', () => {
    expect(periodOf(having({ from: '2027-01-10', to: '2027-01-12' }))).toEqual({
      from: new Date(2027, 0, 10).getTime(),
      to: new Date(2027, 0, 13).getTime(),
    });
    expect(periodOf(noConditions)).toEqual({ from: null, to: null });
  });

  it('may have one day or one border, but not the end before the start', () => {
    expect(datesAreValid(having({ from: '2027-01-10', to: '2027-01-10' }))).toBe(true);
    expect(datesAreValid(having({ to: '2027-01-10' }))).toBe(true);
    expect(datesAreValid(having({ from: '2027-01-11', to: '2027-01-10' }))).toBe(false);
  });

  it('do not have a year that is not typed to the end', () => {
    expect(datesAreValid(having({ from: '0202-01-10' }))).toBe(false);
    expect(datesAreValid(having({ to: '020277-01-10' }))).toBe(false);
  });

  it('narrow the list by everything except the order and spaces', () => {
    expect(isNarrowed(having({ text: '  ', order: 'oldest' }))).toBe(false);
    expect(isNarrowed(having({ text: 'поход' }))).toBe(true);
    expect(isNarrowed(having({ involvement: 'applied' }))).toBe(true);
    expect(isNarrowed(having({ to: '2027-01-10' }))).toBe(true);
  });

  it('mark the settings only for the dates and the order', () => {
    expect(hasOwnSettings(having({ text: 'поход', involvement: 'member' }))).toBe(false);
    expect(hasOwnSettings(having({ order: 'oldest' }))).toBe(true);
    expect(hasOwnSettings(having({ from: '2027-01-10' }))).toBe(true);
  });

  it.each([
    [{}, ''],
    [{ involvement: 'member' }, 'Мои'],
    [{ from: '2027-01-10' }, 'с 10 янв.'],
    [{ to: '2027-01-12' }, 'по 12 янв.'],
    [{ involvement: 'applied', from: '2027-01-10', to: '2027-01-12' }, 'Мои заявки, 10 янв. – 12 янв.'],
  ] satisfies [Partial<SearchConditions>, string][])('are written as a text: %o', (changes, text) => {
    expect(conditionsText(having(changes), now)).toBe(text);
  });
});
