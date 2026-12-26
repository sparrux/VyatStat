import { HttpBackend } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';

import { EventsService } from '../../../api';
import { EventCalendar } from './event-calendar';
import { EventFinder } from './event-finder';
import { newEventValues } from '../domain/event-values';
import { DAY } from '../domain/time';
import { actionRefusalText } from './event-refusals';
import { Events } from './events';
import { SampleApi } from './testing/sample-api';
import { SampleState } from './testing/sample-state';

describe('Events', () => {
  let events: Events;
  let api: SampleApi;

  const timeline = () => TestBed.inject(EventCalendar).events();

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [Events, EventCalendar, EventFinder, SampleApi, { provide: HttpBackend, useExisting: SampleApi }],
    });
    events = TestBed.inject(Events);
    api = TestBed.inject(SampleApi);
  });

  it('reads the opened event', async () => {
    const opened = events.open('rafting');
    expect(events.selected()).toBeUndefined();

    await opened;

    expect(events.selected()).toMatchObject({
      name: 'Большой сплав',
      participates: true,
      registrationIsOpen: true,
      access: { isCreator: true, canPublish: true },
      ownRegistration: null,
    });
  });

  it('keeps the reason of a refused application', async () => {
    await events.open('ropes');

    expect(events.selected()?.ownRegistration).toEqual({ id: 'own', status: 'rejected', reason: 'byOrganizer' });
  });

  it('has nothing to show for an event that is not available', async () => {
    await events.open('unknown');

    expect(events.selected()).toBeNull();
  });

  it('forgets the answer about an event that is not opened any more', async () => {
    const first = events.open('rafting');
    const second = events.open('climbing');

    await Promise.all([first, second]);

    expect(events.selected()?.id).toBe('climbing');
  });

  it('does not load the opened event again', async () => {
    await events.open('rafting');
    await events.open('rafting');

    expect(api.requests).toEqual(['/api/events/rafting']);
  });

  describe('updating', () => {
    it('shows what others have changed, without loading', async () => {
      await events.open('rafting');
      TestBed.inject(SampleState).changeEvent('rafting', { name: 'Байдарки' });

      const updated = events.update(() => false);
      expect(events.selected()?.name).toBe('Большой сплав');
      await updated;

      expect(events.selected()?.name).toBe('Байдарки');
    });

    it('keeps an event that is not available any more only while its form is open', async () => {
      await events.open('rafting');
      TestBed.inject(SampleState).events.set([]);

      await events.update(() => true);
      expect(events.selected()?.id).toBe('rafting');

      await events.update(() => false);
      expect(events.selected()).toBeNull();
    });

    it('asks for nothing when no event is opened', async () => {
      await events.update(() => false);

      expect(api.requests).toEqual([]);
    });
  });

  describe('actions', () => {
    const errorOf = (action: Promise<unknown>) =>
      action.then(
        () => null,
        (error: unknown) => error,
      );

    it('show the event as the server has it afterwards, on the timeline too', async () => {
      await events.open('spring-camp');

      await events.publish('spring-camp');
      expect(events.selected()?.status).toBe('published');
      expect(timeline()).toMatchObject([{ id: 'spring-camp', status: 'published' }]);

      await events.openRegistration('spring-camp');
      expect(events.selected()?.registrationIsOpen).toBe(true);

      await events.closeRegistration('spring-camp');
      expect(events.selected()?.registrationIsOpen).toBe(false);

      await events.cancel('spring-camp');
      expect(timeline()).toMatchObject([{ id: 'spring-camp', status: 'cancelled' }]);

      await events.delete('spring-camp');
      expect(events.selected()).toBeNull();
      expect(timeline()).toEqual([]);
    });

    it('withdraw the application by its id', async () => {
      await events.open('topography');
      await events.apply('topography');
      const { id = '', status } = events.selected()?.ownRegistration ?? {};
      expect(status).toBe('pending');

      await events.withdraw('topography', id);

      expect(events.selected()?.ownRegistration?.status).toBe('cancelled');
    });

    it('change the timeline also when another event is opened meanwhile', async () => {
      await events.open('rafting');
      const cancelled = events.cancel('rafting');
      await events.open('climbing');

      await cancelled;

      expect(events.selected()?.id).toBe('climbing');
      expect(timeline()).toMatchObject([{ id: 'rafting', status: 'cancelled' }]);
    });

    it('read the event again after a refusal', async () => {
      await events.open('topography');
      TestBed.inject(SampleState).changeEvent('topography', { registrationIsOpen: false });
      api.refusals.push({ status: 409, code: 'Events.Registration.Closed' });

      const error = await errorOf(events.apply('topography'));

      expect(actionRefusalText(error)).toBe('Регистрация уже закрыта');
      expect(events.selected()?.registrationIsOpen).toBe(false);
    });

    it('have no text without an answer of the server', async () => {
      await events.open('topography');
      api.refusals.push(null);

      expect(actionRefusalText(await errorOf(events.apply('topography')))).toBeNull();
    });
  });

  describe('form', () => {
    const start = new Date(2027, 0, 10, 10).getTime();
    const values = {
      ...newEventValues({ from: start, to: start + DAY }, 'Asia/Yekaterinburg'),
      ...{ name: ' Ночной выход ', startsAt: '2027-01-10T18:00', endsAt: '2027-01-10T21:00' },
    };

    it('is sent with the time of the place', async () => {
      const send = vi.spyOn(TestBed.inject(EventsService), 'createEvent');

      expect(await events.create(values)).toEqual({ status: 'saved', id: expect.any(String) as unknown });

      expect(send).toHaveBeenCalledWith({
        name: 'Ночной выход',
        description: '',
        schedule: { startsAt: '2027-01-10T18:00', endsAt: '2027-01-10T21:00', timeZoneId: 'Asia/Yekaterinburg' },
        privacy: 'public',
        registrationPolicy: 'manual',
      });
    });

    it('changes the event', async () => {
      await events.open('rafting');

      await events.save('rafting', values);

      expect(events.selected()).toMatchObject({ name: 'Ночной выход', startsAt: Date.parse('2027-01-10T13:00Z') });
      expect(timeline()).toMatchObject([{ id: 'rafting', name: 'Ночной выход' }]);
    });

    it('gets the errors of its fields', async () => {
      const errors = [
        { field: 'schedule.timeZoneId', code: 'Events.Schedule.TimeZoneUnknown', params: {} },
        { field: 'name', code: 'Events.Name.New', params: {} },
      ];
      api.refusals.push({ status: 400, code: 'Common.Validation', errors });

      expect(await events.create(values)).toEqual({
        status: 'refused',
        fields: { timeZone: 'Сервер не знает этот часовой пояс, выберите соседний', name: 'Проверьте это поле' },
        text: null,
      });
    });

    it('stays when the event has been deleted meanwhile', async () => {
      await events.open('rafting');
      TestBed.inject(SampleState).events.set([]);

      expect(await events.save('rafting', values)).toMatchObject({ status: 'refused', fields: {} });

      expect(events.selected()?.id).toBe('rafting');
    });
  });
});
