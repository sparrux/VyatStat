import { Question } from '@vyat/ui';

import { EventAction } from '../domain/event-actions';

/** Asked before the actions that cannot be undone. */
export const confirmations: Partial<Readonly<Record<EventAction, Question<true>>>> = {
  publish: {
    title: 'Опубликовать мероприятие?',
    text: 'Вернуть его в черновик будет нельзя.',
    answers: [{ value: true, label: 'Опубликовать' }],
  },
  leave: {
    title: 'Покинуть мероприятие?',
    text: 'Вернуться можно, только если вас снова примут.',
    answers: [{ value: true, label: 'Покинуть' }],
    cancel: 'Остаться',
  },
  cancel: {
    title: 'Отменить мероприятие?',
    text: 'Участники увидят, что оно отменено. Вернуть его нельзя.',
    answers: [{ value: true, label: 'Отменить мероприятие' }],
    cancel: 'Не отменять',
  },
  delete: {
    title: 'Удалить мероприятие?',
    text: 'Оно пропадёт у всех участников. Вернуть его нельзя.',
    answers: [{ value: true, label: 'Удалить' }],
    cancel: 'Не удалять',
  },
};

export const removeMember = (nickname: string): Question<true> => ({
  title: `Удалить из мероприятия: ${nickname}?`,
  text: 'Роли в мероприятии пропадут. Вернуться можно, только если этого человека снова примут.',
  answers: [{ value: true, label: 'Удалить' }],
  cancel: 'Не удалять',
});

export const removeRole = (name: string): Question<true> => ({
  title: `Удалить роль «${name}»?`,
  text: 'Те, у кого нет других ролей, станут участниками. Вернуть роль нельзя.',
  answers: [{ value: true, label: 'Удалить' }],
  cancel: 'Не удалять',
});

export const unsavedChanges: Question<'save' | 'discard'> = {
  title: 'Сохранить изменения?',
  answers: [
    { value: 'save', label: 'Сохранить' },
    { value: 'discard', label: 'Не сохранять' },
  ],
  cancel: 'Остаться',
};
