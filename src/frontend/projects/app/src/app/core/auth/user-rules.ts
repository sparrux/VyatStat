import { SchemaPath, validate } from '@angular/forms/signals';

// The rules of the user's data (USE_CASES), the same as on the server. An error takes one line under a field.

const LOGIN = /^[A-Za-z0-9_.-]*$/;
const NICKNAME = /^[A-Za-zА-Яа-яЁё0-9 _.-]*$/;

/** What a password must have; a letter and a digit are counted in any alphabet, as the server does it. */
export const passwordRequirements: readonly { text: string; isMet: (password: string) => boolean }[] = [
  { text: 'От 6 до 64 символов', isMet: ({ length }) => length >= 6 && length <= 64 },
  { text: 'Заглавная буква', isMet: (password) => /\p{Lu}/u.test(password) },
  { text: 'Цифра', isMet: (password) => /\p{Nd}/u.test(password) },
  { text: 'Спецсимвол, например «!» или «-»', isMet: (password) => /[^\p{L}\p{Nd}]/u.test(password) },
];

function lengthError(value: string, min: number, max: number): string | undefined {
  if (value.length < min) {
    return `Не меньше ${String(min)} символов`;
  }
  return value.length > max ? `Не больше ${String(max)} символов` : undefined;
}

function loginError(login: string): string | undefined {
  if (!login) {
    return 'Введите логин';
  }
  return LOGIN.test(login) ? lengthError(login, 6, 64) : 'Только латиница, цифры и знаки _ . -';
}

function nicknameError(nickname: string): string | undefined {
  if (!NICKNAME.test(nickname)) {
    return 'Только буквы, цифры и знаки _ . -';
  }
  return nickname.includes('  ') ? 'Уберите лишние пробелы' : lengthError(nickname, 2, 24);
}

function newPasswordError(password: string): string | undefined {
  if (!password) {
    return 'Введите пароль';
  }
  return passwordRequirements.every(({ isMet }) => isMet(password)) ? undefined : 'Выполнены не все требования';
}

function rule(path: SchemaPath<string>, check: (value: string) => string | undefined): void {
  validate(path, ({ value }) => {
    const message = check(value());
    return message ? { kind: 'user-rule', message } : undefined;
  });
}

/** A keyboard of a phone adds a space after a suggested word, so the ends are cut: send the trimmed value. */
export function loginRules(path: SchemaPath<string>): void {
  rule(path, (value) => loginError(value.trim()));
}

/** Send the trimmed value, as with a login. */
export function nicknameRules(path: SchemaPath<string>): void {
  rule(path, (value) => nicknameError(value.trim()));
}

export function newPasswordRules(path: SchemaPath<string>): void {
  rule(path, newPasswordError);
}

/** For a value that is only compared with the saved one: its old rules might have been different. */
export function filledIn(path: SchemaPath<string>, message: string): void {
  rule(path, (value) => (value.trim() ? undefined : message));
}
