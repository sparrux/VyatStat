import { EventItem, EventStatus } from '../domain/event-item';
import { addUnits, DAY, HOUR, startOf, TimeRange } from '../domain/time';

/** The API returns neither the participation (#66) nor the description in one answer; #68 decides how to join them. */
export interface SampleEvent extends EventItem {
  readonly description: string;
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
function randomNumbers(): () => number {
  let seed = 7;
  return () => (seed = (seed * 16_807) % 2_147_483_647) / 2_147_483_647;
}

/** Made-up events around the current moment until the pages are connected to the API (#68). */
export function createSampleEvents(now: number): readonly SampleEvent[] {
  const statusAt = ({ from, to }: TimeRange): EventStatus =>
    now >= to ? 'completed' : now >= from ? 'ongoing' : 'published';

  const near = (
    id: string,
    name: string,
    [firstDay, firstHour]: readonly [number, number],
    [lastDay, lastHour]: readonly [number, number],
    changes: Partial<SampleEvent> = {},
  ): SampleEvent => {
    const at = (day: number, hour: number) =>
      new Date(addUnits(startOf(now, 'day'), 'day', day)).setHours(hour, 0, 0, 0);
    const [startsAt, endsAt] = [at(firstDay, firstHour), at(lastDay, lastHour)];
    const status = statusAt({ from: startsAt, to: endsAt });
    return {
      ...{ id, name, startsAt, endsAt, status, isPrivate: false, participates: false, description: DESCRIPTION },
      ...changes,
    };
  };

  return [
    near('forest-camp', 'Лесной лагерь', [-1, 9], [2, 18], {
      participates: true,
      description: 'Учимся ставить лагерь, готовить на костре и ориентироваться по карте и компасу.',
    }),
    near('topography', 'Занятие по топографии', [1, 10], [1, 17]),
    near('climbing', 'Скалодром', [1, 12], [1, 15], { participates: true, isPrivate: true }),
    near('meeting', 'Собрание организаторов', [1, 13], [1, 14], { participates: true, isPrivate: true }),
    near('winter-hike', 'Зимний поход', [5, 9], [7, 18], {
      participates: true,
      description: 'Двухдневный маршрут на лыжах с ночёвкой в палатках.',
    }),
    near('ice-climbing', 'Ледолазание', [9, 10], [10, 18], { status: 'cancelled' }),
    // Opens only by its link: the timeline does not show drafts
    near('spring-camp', 'Весенний лагерь', [12, 9], [15, 18], { status: 'draft', participates: true }),
    ...pastAndFuture(now, statusAt),
  ];
}

function pastAndFuture(now: number, statusAt: (range: TimeRange) => EventStatus): SampleEvent[] {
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
      const event: SampleEvent = {
        id: `sample-${String(events.length + 1)}`,
        name: kind.names[Math.floor(random() * kind.names.length)] ?? kind.names[0],
        startsAt: from,
        endsAt: to,
        status: random() < 0.05 ? 'cancelled' : statusAt({ from, to }),
        isPrivate: random() < 0.2,
        participates: random() < 0.45,
        description: DESCRIPTION,
      };
      events.push(event);
    }
  }
  // The days around the current moment belong to the events written by hand
  return events.filter(({ startsAt, endsAt }) => endsAt < now - 6 * DAY || startsAt > now + 16 * DAY);
}
