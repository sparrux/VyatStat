import { refusalOf, refusalText } from '../../../core/api-errors';
import { EventValues, SaveResult } from '../domain/event-values';

const isOver = 'Мероприятие уже завершилось или отменено';
const decided = 'Заявку уже рассмотрели или отозвали';

const texts: Readonly<Record<string, string>> = {
  'Events.Event.Forbidden': 'На это больше нет прав',
  'Events.Event.NotFound': 'Мероприятие удалили, или оно открыто только участникам',
  'Events.Event.NotDraft': 'Мероприятие уже опубликовано',
  'Events.Event.StartsInPast': 'Дата начала уже прошла',
  'Events.Event.NotPublished': 'Открыть регистрацию уже нельзя: мероприятие началось или отменено',
  'Events.Event.NotCancellable': isOver,
  'Events.Event.ReadOnly': isOver,
  'Events.Event.OnlyDescriptionEditable': 'Мероприятие уже началось: изменить можно только описание',
  'Events.Registration.Closed': 'Регистрация уже закрыта',
  'Events.Registration.AlreadyMember': 'Вы уже участвуете',
  'Events.Registration.AlreadyPending': 'Заявка уже подана',
  'Events.Registration.NotFound': decided,
  'Events.Registration.NotPending': decided,
  'Events.Member.NotFound': 'Этого участника уже удалили',
  'Events.Member.UserNotFound': 'Этого пользователя больше нет',
  'Events.Member.AlreadyMember': 'Этот пользователь уже участвует',
  'Events.Role.BeyondOwnPermissions': 'В роли есть права, которых нет у вас',
  'Events.Role.NotFound': 'Эту роль уже удалили',
  'Events.Role.NameTaken': 'Такая роль уже есть',
};

/** Why the server has refused an action with the event. */
export const actionRefusalText = (error: unknown): string | null => refusalText(error, texts);

/** The paths of the request. */
const fields: Readonly<Record<string, keyof EventValues>> = {
  name: 'name',
  description: 'description',
  'schedule.startsAt': 'startsAt',
  'schedule.endsAt': 'endsAt',
  'schedule.timeZoneId': 'timeZone',
};

/** The form has the rules of the server, so these are left to what a browser may know differently: the time zones. */
const fieldTexts: Readonly<Record<string, string>> = {
  'Events.Schedule.TimeZoneUnknown': 'Сервер не знает этот часовой пояс, выберите соседний',
  'Events.Schedule.StartsAtInvalid': 'Этого времени нет: часы переводят вперёд',
  'Events.Schedule.EndsAtInvalid': 'Этого времени нет: часы переводят вперёд',
  'Events.Schedule.EndsBeforeStart': 'Должно быть позже начала',
};

/** Why the server has not saved the form. */
export function saveRefusal(error: unknown): SaveResult {
  const found = (refusalOf(error)?.errors ?? []).flatMap(({ field, code }) =>
    field in fields ? [[fields[field], fieldTexts[code] ?? 'Проверьте это поле'] as const] : [],
  );
  return found.length > 0
    ? { status: 'refused', fields: Object.fromEntries(found), text: null }
    : { status: 'refused', fields: {}, text: actionRefusalText(error) };
}
