import { HttpBackend } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';

import { Events } from './events';
import { SampleApi } from './sample-api';

describe('Events', () => {
  let events: Events;
  let api: SampleApi;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [Events, SampleApi, { provide: HttpBackend, useExisting: SampleApi }],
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

    expect(events.selected()?.ownRegistration).toEqual({ status: 'rejected', reason: 'byOrganizer' });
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
});
