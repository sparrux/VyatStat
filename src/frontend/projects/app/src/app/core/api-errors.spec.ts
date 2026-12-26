import { HttpErrorResponse } from '@angular/common/http';

import { isRefusedWith, refusalText } from './api-errors';

describe('Errors of the API', () => {
  const refusal = (code: string, errors: readonly { code: string }[] | null = null) =>
    new HttpErrorResponse({ status: 400, error: { code, errors } });

  it('have a text for a known code and a common one for the others', () => {
    expect(refusalText(refusal('Common.NotFound'))).toBe('Этого больше нет');
    expect(refusalText(refusal('Events.Something.New'))).toBe('Не получилось. Попробуйте ещё раз');
  });

  it.each([null, '', '<html>Bad Gateway</html>', {}])('have no text without an answer of the API: %j', (error) => {
    expect(refusalText(new HttpErrorResponse({ status: 502, error }))).toBeNull();
  });

  it('are found among the validation errors', () => {
    const error = refusal('Common.Validation', [{ code: 'Identity.Login.TooShort' }]);

    expect(isRefusedWith(error, 'Identity.Login.TooShort')).toBe(true);
    expect(isRefusedWith(error, 'Identity.Login.TooLong')).toBe(false);
  });

  it('do not hide an error of the code', () => {
    const bug = new TypeError('x is undefined');

    expect(() => refusalText(bug)).toThrow(bug);
  });
});
