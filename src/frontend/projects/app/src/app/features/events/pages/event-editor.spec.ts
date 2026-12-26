import { HOUR, TimeRange } from '../domain/time';
import { EventEditor } from './event-editor';

const from = new Date(2027, 0, 10, 10).getTime();
const range: TimeRange = { from, to: from + 8 * HOUR };
const later: TimeRange = { from: from + 24 * HOUR, to: from + 32 * HOUR };

describe('EventEditor', () => {
  let editor: EventEditor;

  beforeEach(() => {
    editor = new EventEditor();
    editor.create(range);
  });

  it('shows the bar of a new event on the timeline', () => {
    expect(editor.changed()).toBe(false);
    expect(editor.bar()).toMatchObject({
      eventId: null,
      name: 'Новое мероприятие',
      startsAt: range.from,
      endsAt: range.to,
      locked: false,
    });
  });

  it('changes the fields after the bar is dragged', () => {
    editor.setDates(later);

    expect(editor.values().startsAt).toBe('2027-01-11T10:00');
    expect(editor.changed()).toBe(true);
  });

  it('keeps the bar while a date is not finished', () => {
    editor.values.update((values) => ({ ...values, endsAt: '' }));

    expect(editor.bar()).toMatchObject({ startsAt: range.from, endsAt: range.to });
  });

  it('only changes the dates when a new event is already open', () => {
    editor.values.update((values) => ({ ...values, name: 'Поход' }));

    editor.create(later);

    expect(editor.values().name).toBe('Поход');
    expect(editor.bar()).toMatchObject({ startsAt: later.from, endsAt: later.to });
  });

  it('has no bar and no changes after closing', () => {
    editor.setDates(later);

    editor.close();

    expect(editor.bar()).toBeNull();
    expect(editor.changed()).toBe(false);
  });
});
