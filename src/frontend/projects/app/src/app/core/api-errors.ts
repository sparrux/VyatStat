import { HttpErrorResponse } from '@angular/common/http';

import { ErrorResponse } from '../api/model';

const texts: Readonly<Partial<Record<string, string>>> = {
  'Common.Unauthorized': 'Сессия закончилась, войдите ещё раз',
  'Common.Forbidden': 'На это больше нет прав',
  'Common.NotFound': 'Этого больше нет',
  'Common.ConcurrentChange': 'Данные только что изменил кто-то другой. Попробуйте ещё раз',
  'Common.Antiforgery': 'Обновите страницу и попробуйте ещё раз',
};
const OTHER = 'Не получилось. Попробуйте ещё раз';

/**
 * The refusal of the API. `null` when it has not answered: there is no connection, or a proxy has answered instead,
 * because every error of the API has a code. An error that is not about a request is thrown again.
 */
export function refusalOf(error: unknown): ErrorResponse | null {
  if (!(error instanceof HttpErrorResponse)) {
    throw error;
  }
  const body = error.error as Partial<ErrorResponse> | string | null;
  return typeof body === 'object' && typeof body?.code === 'string' ? (body as ErrorResponse) : null;
}

/** Whether the API has refused with this code, also when it is one of the validation errors. */
export function isRefusedWith(error: unknown, code: string): boolean {
  const refusal = refusalOf(error);
  return refusal?.code === code || (refusal?.errors ?? []).some((item) => item.code === code);
}

/**
 * What to show next to the action; a feature adds the texts for its own codes. `null` without the connection: the
 * message about it is over the page.
 */
export function refusalText(
  error: unknown,
  featureTexts: Readonly<Partial<Record<string, string>>> = {},
): string | null {
  const refusal = refusalOf(error);
  return refusal && (featureTexts[refusal.code] ?? texts[refusal.code] ?? OTHER);
}
