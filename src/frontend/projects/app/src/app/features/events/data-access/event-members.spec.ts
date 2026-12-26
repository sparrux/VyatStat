import { TestBed } from '@angular/core/testing';

import { EventMembers } from './event-members';
import { Events } from './events';

describe('EventMembers', () => {
  let people: EventMembers;
  let events: Events;

  const finish = async (action: Promise<unknown>) => {
    await vi.runAllTimersAsync();
    await action;
  };
  const open = (id: string) => finish(people.open(id));
  const members = () => people.members.loaded()?.items ?? [];
  const total = () => people.members.loaded()?.total;
  const memberNamed = (nickname: string) => members().find((member) => member.nickname === nickname);
  const roleNames = (nickname: string) => memberNamed(nickname)?.roles.map(({ name }) => name);

  beforeEach(() => {
    vi.useFakeTimers({ now: new Date(2027, 5, 15, 12) });
    people = TestBed.inject(EventMembers);
    events = TestBed.inject(Events);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('is empty until the people of the event are loaded', async () => {
    const opened = people.open('rafting');
    expect(people.members.loaded()).toBeNull();

    await finish(opened);

    expect(members()[0]).toMatchObject({ nickname: 'Север', isSelf: true });
  });

  it('shows the last opened event', async () => {
    void people.open('rafting');
    await open('spring-camp');

    expect(total()).toBe(1);
  });

  it('loads a long list by parts', async () => {
    await open('rafting');
    expect(members()).toHaveLength(20);

    // The second call comes while the first one is loading
    await finish(Promise.all([people.members.loadMore(), people.members.loadMore()]));
    expect(members()).toHaveLength(40);

    await finish(people.members.loadMore());
    await finish(people.members.loadMore());
    expect(members()).toHaveLength(total() ?? 0);
  });

  it('finds users by a part of the nickname and marks the members', async () => {
    await open('spring-camp');
    await finish(people.search(' СОКО'));
    expect(people.users.loaded()?.items).toEqual([{ id: 'Сокол', nickname: 'Сокол', participates: false }]);

    await finish(people.add('spring-camp', 'Сокол'));

    expect(people.users.loaded()?.items[0].participates).toBe(true);
    expect(roleNames('Сокол')).toEqual(['Участник']);
  });

  it('forgets the answer to an old search', async () => {
    await open('spring-camp');
    void people.search('лиса');
    await finish(people.search('барс'));

    expect(people.users.loaded()?.items.map(({ nickname }) => nickname)).toEqual(['Барс']);
  });

  it('approves the application of a user who is added directly', async () => {
    await open('rafting');
    const applicant = people.pending.loaded()?.items[0];
    const before = total() ?? 0;

    await finish(people.add('rafting', applicant?.nickname ?? ''));

    expect(total()).toBe(before + 1);
    expect(people.pending.loaded()?.items).not.toContainEqual(applicant);
    expect(people.history.loaded()?.items[0]).toMatchObject({ id: applicant?.id, outcome: { status: 'approved' } });
  });

  it('makes a member of an approved applicant only', async () => {
    await open('rafting');
    const [first, second] = people.pending.loaded()?.items ?? [];
    const before = total() ?? 0;

    await finish(people.approve('rafting', first.id));
    await finish(people.reject('rafting', second.id));

    expect(total()).toBe(before + 1);
    expect(people.pending.loaded()?.total).toBe(2);
    expect(people.history.loaded()?.items.slice(0, 2)).toMatchObject([
      { id: second.id, outcome: { status: 'rejected', reason: 'byOrganizer' } },
      { id: first.id, outcome: { status: 'approved' } },
    ]);
  });

  it('removes a member', async () => {
    await open('rafting');
    const before = total() ?? 0;
    const removed = members()[3];

    await finish(people.remove('rafting', removed.id));

    expect(total()).toBe(before - 1);
    expect(members()).not.toContainEqual(removed);
  });

  it('changes the rights of the user together with their roles', async () => {
    await open('forest-camp');
    expect(events.find('forest-camp')?.access.canEditInfo).toBe(true);

    await finish(people.assignRoles('forest-camp', memberNamed('Север')?.id ?? '', ['participant']));

    expect(events.find('forest-camp')?.access).toMatchObject({ canEditInfo: false, canAssignRoles: false });
  });

  it('follows the user who joins and leaves', async () => {
    await open('orienteering');
    const before = total() ?? 0;

    await finish(events.apply('orienteering'));
    expect(total()).toBe(before + 1);
    // The latest participant is at the end
    await finish(people.members.loadMore());
    expect(roleNames('Север')).toEqual(['Участник']);

    await finish(events.leave('orienteering'));
    expect(total()).toBe(before);
  });

  it('rejects the waiting applications of a cancelled event', async () => {
    await open('rafting');

    await finish(events.cancel('rafting'));

    expect(people.pending.loaded()?.total).toBe(0);
    expect(people.history.loaded()?.items[0].outcome).toEqual({ status: 'rejected', reason: 'eventCancelled' });
  });
});
