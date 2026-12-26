import { HttpBackend } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { Session, User } from '../../../core/auth/session';
import { EventRole, noPermissions } from '../domain/roles';
import { EventCalendar } from './event-calendar';
import { EventFinder } from './event-finder';
import { EventMembers } from './event-members';
import { actionRefusalText } from './event-refusals';
import { Events } from './events';
import { SampleApi } from './testing/sample-api';
import { SampleState } from './testing/sample-state';

describe('EventMembers', () => {
  let people: EventMembers;
  let events: Events;
  let api: SampleApi;

  const open = async (id: string) => {
    await events.open(id);
    await people.show(events.selected() ?? null);
  };
  const access = () => events.selected()?.access;
  const members = () => people.members.loaded()?.items ?? [];
  const total = () => people.members.loaded()?.total;
  const memberNamed = (nickname: string) => members().find((member) => member.nickname === nickname);
  const roleNames = (nickname: string) => memberNamed(nickname)?.roles.map(({ name }) => name);
  const roleOf = (id: string): EventRole => {
    const role = people.roles().find((item) => item.id === id);
    if (!role) {
      throw new Error(`There is no role ${id}`);
    }
    return role;
  };
  /** What is asked about the people of the event, without the pages. */
  const asked = () =>
    api.requests.flatMap((url) => /^\/api\/events\/[^/]+\/([^&]+?)(?:[?&]page=.*)?$/.exec(url)?.[1] ?? []).sort();
  const errorOf = (action: Promise<unknown>) =>
    action.then(
      () => null,
      (error: unknown) => error,
    );

  beforeEach(() => {
    const session: Partial<Session> = {
      user: signal<User | null>({ id: 'Север', login: 'sever.k', nickname: 'Север' }),
    };
    TestBed.configureTestingModule({
      providers: [
        ...[EventMembers, Events, EventCalendar, EventFinder],
        ...[SampleApi, { provide: HttpBackend, useExisting: SampleApi }, { provide: Session, useValue: session }],
      ],
    });
    people = TestBed.inject(EventMembers);
    events = TestBed.inject(Events);
    api = TestBed.inject(SampleApi);
  });

  describe('reading', () => {
    it('is empty until the people of the event are loaded', async () => {
      await events.open('rafting');
      const shown = people.show(events.selected() ?? null);
      expect(people.members.loaded()).toBeNull();

      await shown;

      expect(members()[0]).toMatchObject({ nickname: 'Север', isSelf: true });
      expect(members()[1].isSelf).toBe(false);
    });

    it('names the built-in roles in Russian', async () => {
      await open('rafting');

      expect(roleNames('Север')).toEqual(['Создатель', 'Организатор']);
      expect(people.roles().map(({ name }) => name)).toEqual([
        ...['Создатель', 'Организатор', 'Участник'],
        ...['Заместитель', 'Инструктор', 'Повар'],
      ]);
    });

    it('asks only for what the user may see', async () => {
      await open('topography');
      expect(asked()).toEqual(['members']);

      api.requests.length = 0;
      await open('climbing');
      expect(asked()).toEqual(['members', 'roles']);

      api.requests.length = 0;
      await open('rafting');
      expect(asked()).toEqual(['members', 'registrations?isResolved=false', 'registrations?isResolved=true', 'roles']);
    });

    it('does not repeat for the same answer about the event', async () => {
      await open('topography');
      await people.show(events.selected() ?? null);

      expect(asked()).toEqual(['members']);
    });

    it('shows the last opened event', async () => {
      await events.open('rafting');
      const first = people.show(events.selected() ?? null);
      await Promise.all([first, open('spring-camp')]);

      expect(total()).toBe(1);
      expect(people.pending.loaded()).toBeNull();
      expect(people.roles()).toHaveLength(3);
    });

    it('loads a long list by parts', async () => {
      await open('rafting');
      expect(members()).toHaveLength(20);

      await people.members.loadMore();
      await people.members.loadMore();

      expect(members()).toHaveLength(total() ?? 0);
    });
  });

  describe('members', () => {
    it('are found by a part of the nickname and marked after adding', async () => {
      await open('spring-camp');
      await people.search(' СОКО');
      expect(people.users.loaded()?.items).toEqual([{ id: 'Сокол', nickname: 'Сокол', participates: false }]);

      await people.add('spring-camp', 'Сокол');

      expect(people.users.loaded()?.items[0].participates).toBe(true);
      expect(roleNames('Сокол')).toEqual(['Участник']);
    });

    it('are marked also when someone else has added them', async () => {
      await open('spring-camp');
      await people.search('сокол');
      TestBed.inject(SampleState).admit('spring-camp', 'Сокол');
      api.refusals.push({ status: 409, code: 'Events.Member.AlreadyMember' });

      const error = await errorOf(people.add('spring-camp', 'Сокол'));

      expect(actionRefusalText(error)).toBe('Этот пользователь уже участвует');
      expect(people.users.loaded()?.items[0].participates).toBe(true);
      expect(total()).toBe(2);
    });

    it('are removed, and the list keeps its length', async () => {
      await open('rafting');
      await people.members.loadMore();
      const before = total() ?? 0;
      const removed = members()[3];

      await people.remove('rafting', removed.id);

      expect(total()).toBe(before - 1);
      expect(members()).toHaveLength(40);
      expect(members().map(({ id }) => id)).not.toContain(removed.id);
    });

    it('change the rights of the user together with their roles', async () => {
      await open('forest-camp');
      expect(people.pending.loaded()).not.toBeNull();

      await people.assignRoles('forest-camp', memberNamed('Север')?.id ?? '', ['participant']);

      expect(access()).toMatchObject({ canEditInfo: false, canAssignRoles: false });
      // The user does not see the applications any more
      expect(people.pending.loaded()).toBeNull();
      expect(people.roles()).toEqual([]);
    });

    it('follow the user who joins and leaves', async () => {
      await open('orienteering');
      const before = total() ?? 0;

      await events.apply('orienteering');
      await people.show(events.selected() ?? null);
      expect(total()).toBe(before + 1);

      await events.leave('orienteering');
      await people.show(events.selected() ?? null);
      expect(total()).toBe(before);
    });
  });

  describe('applications', () => {
    it('make a member of an approved applicant only', async () => {
      await open('rafting');
      const [first, second] = people.pending.loaded()?.items ?? [];
      const before = total() ?? 0;

      await people.decide('rafting', first.id, 'approve');
      await people.decide('rafting', second.id, 'reject');

      expect(total()).toBe(before + 1);
      expect(people.pending.loaded()?.total).toBe(2);
      expect(people.history.loaded()?.items.slice(0, 2)).toMatchObject([
        { id: second.id, outcome: { status: 'rejected', reason: 'byOrganizer' } },
        { id: first.id, outcome: { status: 'approved' } },
      ]);
    });

    it('are read again after a refusal', async () => {
      await open('rafting');
      const [first] = people.pending.loaded()?.items ?? [];
      TestBed.inject(SampleState).reject('rafting', 'byOrganizer', first.id);
      api.refusals.push({ status: 409, code: 'Events.Registration.NotPending' });

      const error = await errorOf(people.decide('rafting', first.id, 'approve'));

      expect(actionRefusalText(error)).toBe('Заявку уже рассмотрели или отозвали');
      expect(people.pending.loaded()?.total).toBe(3);
    });
  });

  describe('roles', () => {
    it('are created without members', async () => {
      await open('rafting');

      const permissions = { ...noPermissions, canAddActors: true };
      await people.saveRole('rafting', null, { name: ' Медик ', permissions });

      expect(people.roles().at(-1)).toMatchObject({ name: 'Медик', kind: 'custom', permissions });
    });

    it('show their new name at the members', async () => {
      await open('rafting');
      const instructor = members().find(({ roles }) => roles.some(({ id }) => id === 'instructor'));

      await people.saveRole('rafting', roleOf('instructor'), { name: 'Наставник', permissions: noPermissions });

      expect(roleNames(instructor?.nickname ?? '')).toEqual(['Наставник', 'Участник']);
    });

    it('go to the server with the name it knows when they are built in', async () => {
      await open('rafting');
      const send = vi.spyOn(api, 'handle');
      const permissions = { ...noPermissions, canAddActors: true };

      await people.saveRole('rafting', roleOf('organizer'), { name: 'Организатор', permissions });

      expect(send.mock.calls[0][0].body).toEqual({ name: 'Organizer', permissions });
      expect(roleOf('organizer')).toMatchObject({ name: 'Организатор', permissions });
    });

    it('leave their members participants when they are deleted', async () => {
      await open('rafting');
      const cook = members().find(({ roles }) => roles.some(({ id }) => id === 'cook'))?.nickname ?? '';

      await people.removeRole('rafting', 'cook');

      expect(people.roles().map(({ id }) => id)).not.toContain('cook');
      expect(roleNames(cook)).toEqual(['Участник']);
    });

    it('change the rights of the user who has them', async () => {
      await open('climbing');
      expect(access()).toMatchObject({ canEditInfo: true, canManageRoles: true });

      await people.saveRole('climbing', roleOf('deputy'), {
        name: 'Заместитель',
        permissions: { ...noPermissions, canManageRoles: true },
      });
      expect(access()).toMatchObject({ canEditInfo: false, canManageRoles: true });

      await people.removeRole('climbing', 'deputy');
      expect(access()?.canManageRoles).toBe(false);
    });
  });
});
