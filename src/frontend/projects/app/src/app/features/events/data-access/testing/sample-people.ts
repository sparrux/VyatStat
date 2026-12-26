import { EventDetails } from '../../domain/event-details';
import { Member } from '../../domain/members';
import { PendingRegistration, RegistrationOutcome, ResolvedRegistration } from '../../domain/registrations';
import { EventRole, RoleKind } from '../../domain/roles';
import { DAY, HOUR } from '../../domain/time';
import { accessOf, randomNumbers, USER } from './sample-events';

/** A sample user is known only by the nickname, so it is their id too. */
export const sampleUsers: readonly string[] = (
  'Лиса Барс Вереск Сокол Мята Гром Ёжик Волна Компас Рысь Туман Костёр Ива Беркут Снежинка Гранит Искра Филин ' +
  'Клён Ветер Росомаха Кедр Тайга Выдра Штурман Рябина Полоз Метель Ястреб Брусника Утёс Чайка Лось Зарница ' +
  'Карабин Синица Байкал Пихта Стриж Радуга Дозор Куница Лавина Ольха Ворон Морошка Шторм Белка Азимут Осока ' +
  'Глухарь Пурга Кремень Ласка Маяк Черника Перевал Сойка Якорь Полынь Буран Иволга Скала Журавль'
).split(' ');

export interface SampleMember extends Member {
  readonly joinedAt: number;
}

/** The members of an event, its roles and the applications for it. */
export interface EventPeople {
  readonly roles: readonly EventRole[];
  readonly members: readonly SampleMember[];
  /** From the old ones to the new ones. */
  readonly pending: readonly PendingRegistration[];
  /** From the new ones to the old ones. */
  readonly history: readonly ResolvedRegistration[];
}

const role = (id: string, name: string, kind: RoleKind, permissions: EventRole['permissions']): EventRole => ({
  id,
  name,
  kind,
  permissions,
});

const builtIn = {
  creator: role('creator', 'Создатель', 'creator', accessOf.creator),
  organizer: role('organizer', 'Организатор', 'organizer', accessOf.organizer),
  participant: role('participant', 'Участник', 'participant', accessOf.participant),
};
const custom = {
  deputy: role('deputy', 'Заместитель', 'custom', accessOf.deputy),
  instructor: role('instructor', 'Инструктор', 'custom', { ...accessOf.guest, canAddActors: true }),
  cook: role('cook', 'Повар', 'custom', accessOf.guest),
};

/** How many people besides the user are in the events written by hand. */
const sizes: Readonly<Record<string, number>> = { rafting: 45, 'forest-camp': 27 };

export const createMember = (nickname: string, joinedAt: number, roles: readonly EventRole[]): SampleMember => ({
  id: `member-${nickname}`,
  nickname,
  isSelf: nickname === USER,
  joinedAt,
  roles,
});

export function createSamplePeople(event: EventDetails, now: number): EventPeople {
  const random = randomNumbers(Array.from(event.id).reduce((sum, letter) => sum * 3 + letter.charCodeAt(0), 7));
  const size = event.status === 'draft' ? 0 : (sizes[event.id] ?? 3 + Math.floor(random() * 20));
  const hasOwnRoles = ['rafting', 'forest-camp', 'climbing'].includes(event.id);
  const others = sampleUsers.filter((nickname) => nickname !== event.creator);
  const firstDay = Math.min(now, event.startsAt) - 20 * DAY;

  const creatorRoles = [builtIn.creator, builtIn.organizer];
  const members: SampleMember[] = [
    { ...createMember(event.creator, firstDay, creatorRoles), isSelf: event.access.isCreator },
  ];
  const start = Math.floor(random() * others.length);
  const strangers = [...others.slice(start), ...others.slice(0, start)];
  strangers.splice(0, size).forEach((nickname, index) => {
    const roles = hasOwnRoles
      ? ({ 3: [custom.deputy], 5: [custom.instructor, builtIn.participant], 8: [custom.cook] }[index] ?? null)
      : null;
    members.push(
      createMember(
        nickname,
        firstDay + (index + 1) * 5 * HOUR,
        roles ?? [builtIn[index === 1 ? 'organizer' : 'participant']],
      ),
    );
  });
  if (event.participates && !event.access.isCreator) {
    const { canEditInfo, canManageRoles } = event.access;
    const own = canManageRoles ? custom.deputy : canEditInfo ? builtIn.organizer : builtIn.participant;
    members.push(createMember(USER, firstDay + 12 * HOUR, [own]));
  }

  return {
    roles: [...Object.values(builtIn), ...(hasOwnRoles ? Object.values(custom) : [])],
    members,
    pending:
      event.id === 'rafting'
        ? strangers.splice(0, 4).map((nickname, index) => ({
            id: `pending-${nickname}`,
            nickname,
            createdAt: now - (4 - index) * 7 * HOUR,
          }))
        : [],
    history: hasOwnRoles ? createHistory(event, members, strangers, Math.min(now, event.startsAt)) : [],
  };
}

function createHistory(
  { status }: EventDetails,
  members: readonly SampleMember[],
  strangers: readonly string[],
  lastMoment: number,
): ResolvedRegistration[] {
  const refused: RegistrationOutcome[] = [
    status === 'published' ? { status: 'cancelled' } : { status: 'rejected', reason: 'eventStarted' },
    { status: 'rejected', reason: 'byOrganizer' },
    { status: 'cancelled' },
  ];
  const resolved = (nickname: string, resolvedAt: number, outcome: RegistrationOutcome): ResolvedRegistration => ({
    id: `resolved-${nickname}`,
    nickname,
    resolvedAt,
    outcome,
  });
  return [
    ...refused.map((outcome, index) => resolved(strangers[index], lastMoment - index * 9 * HOUR, outcome)),
    ...members
      .filter(({ isSelf, roles }) => !isSelf && roles.every(({ kind }) => kind !== 'creator'))
      .map(({ nickname, joinedAt }) => resolved(nickname, joinedAt, { status: 'approved' })),
  ].sort((a, b) => b.resolvedAt - a.resolvedAt);
}

/** What a member has without any other role. */
export const participantRoles = (roles: readonly EventRole[]): readonly EventRole[] =>
  roles.filter(({ kind }) => kind === 'participant');
