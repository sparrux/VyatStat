import { EventAccess, EventDetails } from '../domain/event-details';
import { EventStatus } from '../domain/event-item';
import { allPermissions, noPermissions } from '../domain/roles';
import { addUnits, DAY, HOUR, startOf, TimeRange } from '../domain/time';
import { browserTimeZone } from '../domain/zoned-time';

const guest: EventAccess = { ...noPermissions, isCreator: false };
/** By default an organizer may do everything except changing the roles themselves. */
const organizer: EventAccess = { ...allPermissions, canManageRoles: false, isCreator: false };
/** A role of an event that gives only a part of the rights and lets change the roles within them. */
const deputy: EventAccess = { ...guest, canEditInfo: true, canManageRoles: true };
const creator: EventAccess = { ...allPermissions, isCreator: true };

/** A participant has no rights in the event, as a guest. */
export const accessOf = { guest, participant: guest, organizer, deputy, creator } as const;

/** The nickname of the current user in the made-up data. */
export const USER = 'Север';

/** An event with what only the lists of the server know. */
export interface SampleEvent extends EventDetails {
  readonly createdAt: number;
}

type Names = readonly [string, ...string[]];

/** Kinds of events by how often they happen: up to `chance` out of 1. */
const kinds: readonly { chance: number; names: Names; hour: number; duration: (random: number) => number }[] = [
  {
    chance: 0.4,
    names: ['Вечерняя тренировка', 'Скалодром', 'Техника вязки узлов', 'Общая физподготовка'],
    hour: 18,
    duration: (random) => (2 + Math.floor(random * 2)) * HOUR,
  },
  {
    chance: 0.65,
    names: ['Занятие по топографии', 'Первая помощь: практика', 'День снаряжения', 'Кросс на 10 км'],
    hour: 10,
    duration: (random) => (6 + Math.floor(random * 4)) * HOUR,
  },
  {
    chance: 0.92,
    names: ['Выезд на скалы', 'Поход выходного дня', 'Полевые учения', 'Соревнования по ориентированию'],
    hour: 9,
    duration: (random) => (33 + 24 * Math.floor(random * 2)) * HOUR,
  },
  {
    chance: 1,
    names: ['Зимний поход', 'Летние сборы', 'Большой сплав', 'Горный лагерь'],
    hour: 8,
    duration: (random) => (4 + Math.floor(random * 6)) * DAY + 10 * HOUR,
  },
];

const DESCRIPTION = 'Сбор за 20 минут до начала. Список снаряжения и план пришлёт организатор.';

/** The same numbers after every reload. */
export function randomNumbers(seed = 7): () => number {
  return () => (seed = (seed * 16_807) % 2_147_483_647) / 2_147_483_647;
}

/**
 * Made-up events until the pages are connected to the API (#68). The ones around the current moment show every state of
 * the main button.
 */
export function createSampleEvents(now: number): readonly SampleEvent[] {
  const statusAt = ({ from, to }: TimeRange): EventStatus =>
    now >= to ? 'completed' : now >= from ? 'ongoing' : 'published';

  const common = {
    isPrivate: false,
    participates: false,
    description: DESCRIPTION,
    timeZone: browserTimeZone(),
    registrationIsOpen: false,
    registrationPolicy: 'manual',
    creator: 'Лиса',
    access: accessOf.guest,
    ownRegistration: null,
  } as const;
  const own = { participates: true, access: accessOf.creator, creator: USER } as const;

  const near = (
    id: string,
    name: string,
    [firstDay, firstHour]: readonly [number, number],
    [lastDay, lastHour]: readonly [number, number],
    changes: Partial<EventDetails> = {},
  ): SampleEvent => {
    const at = (day: number, hour: number) =>
      new Date(addUnits(startOf(now, 'day'), 'day', day)).setHours(hour, 0, 0, 0);
    const [startsAt, endsAt] = [at(firstDay, firstHour), at(lastDay, lastHour)];
    const status = statusAt({ from: startsAt, to: endsAt });
    const createdAt = Math.min(now, startsAt) - (20 + name.length) * DAY;
    return { ...common, id, name, startsAt, endsAt, createdAt, status, ...changes };
  };

  return [
    near('forest-camp', 'Лесной лагерь', [-1, 9], [2, 18], {
      participates: true,
      access: accessOf.organizer,
      description:
        'Учимся ставить лагерь, готовить на костре и ориентироваться по карте и компасу.\n\n' +
        'Что взять с собой: https://example.com/snaryazhenie.',
    }),
    near('topography', 'Занятие по топографии', [1, 10], [1, 17], { registrationIsOpen: true }),
    near('climbing', 'Скалодром', [1, 12], [1, 15], { participates: true, isPrivate: true, access: accessOf.deputy }),
    near('meeting', 'Собрание организаторов', [1, 13], [1, 14], { ...own, isPrivate: true }),
    near('first-aid', 'Первая помощь: практика', [3, 10], [3, 16], {
      registrationIsOpen: true,
      ownRegistration: { id: 'own', status: 'pending' },
    }),
    near('winter-hike', 'Зимний поход', [5, 9], [7, 18], {
      participates: true,
      registrationIsOpen: true,
      timeZone: 'Asia/Yekaterinburg',
      description: 'Двухдневный маршрут на лыжах с ночёвкой в палатках.',
    }),
    near('orienteering', 'Соревнования по ориентированию', [8, 10], [8, 15], {
      registrationIsOpen: true,
      registrationPolicy: 'auto',
    }),
    near('ice-climbing', 'Ледолазание', [9, 10], [10, 18], {
      status: 'cancelled',
      ownRegistration: { id: 'own', status: 'rejected', reason: 'eventCancelled' },
    }),
    near('ropes', 'Техника вязки узлов', [11, 18], [11, 20], {
      registrationIsOpen: true,
      ownRegistration: { id: 'own', status: 'rejected', reason: 'byOrganizer' },
    }),
    near('equipment', 'День снаряжения', [13, 10], [13, 14]),
    near('rafting', 'Большой сплав', [14, 9], [16, 18], { ...own, registrationIsOpen: true }),
    // Drafts open only by their links: the timeline does not show them
    near('spring-camp', 'Весенний лагерь', [12, 9], [15, 18], { ...own, status: 'draft' }),
    near('late-draft', 'Осенний слёт', [-4, 9], [-3, 18], { ...own, status: 'draft' }),
    ...pastAndFuture(now, statusAt, common),
  ];
}

function pastAndFuture(
  now: number,
  statusAt: (range: TimeRange) => EventStatus,
  common: Omit<EventDetails, 'id' | 'name' | 'startsAt' | 'endsAt' | 'status'>,
): SampleEvent[] {
  const random = randomNumbers();
  const events: SampleEvent[] = [];
  const thisMonth = startOf(now, 'month');
  for (let month = -8 * 12; month <= 5; month++) {
    for (let left = 1 + Math.floor(random() * 5); left > 0; left--) {
      const share = random();
      const kind = kinds.find(({ chance }) => share < chance) ?? kinds[0];
      const day = addUnits(addUnits(thisMonth, 'month', month), 'day', Math.floor(random() * 28));
      const from = new Date(day).setHours(kind.hour);
      const to = from + kind.duration(random());
      const status = random() < 0.05 ? 'cancelled' : statusAt({ from, to });
      const isPrivate = random() < 0.2;
      // A guest does not see a private event
      const participates = random() < 0.45 || isPrivate;
      events.push({
        ...common,
        id: `sample-${String(events.length + 1)}`,
        name: kind.names[Math.floor(random() * kind.names.length)] ?? kind.names[0],
        ...{ startsAt: from, endsAt: to, createdAt: Math.min(now, from) - 30 * DAY, status, isPrivate, participates },
        registrationIsOpen: status === 'published' && random() < 0.5,
      });
    }
  }
  // The days around the current moment belong to the events written by hand
  return events.filter(({ startsAt, endsAt }) => endsAt < now - 6 * DAY || startsAt > now + 16 * DAY);
}
