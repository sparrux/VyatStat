import { Injector, runInInjectionContext, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { form, SchemaPath } from '@angular/forms/signals';

import { loginRules, newPasswordRules, nicknameRules } from './user-rules';

// The same limits as in UserValidationRulesTests of the backend
describe('Rules of the user', () => {
  const errorOf = (rules: (path: SchemaPath<string>) => void, value: string) =>
    runInInjectionContext(TestBed.inject(Injector), () => form(signal(value), rules)().errors()[0]?.message);

  it.each(['sever1', 'Sever.k_1-2', 'a'.repeat(64), ' sever.k '])('accepts the login "%s"', (login) => {
    expect(errorOf(loginRules, login)).toBeUndefined();
  });

  it.each([
    ['', 'Введите логин'],
    ['sever', 'Не меньше 6 символов'],
    ['a'.repeat(65), 'Не больше 64 символов'],
    ['север.к', 'Только латиница, цифры и знаки _ . -'],
    ['sever k', 'Только латиница, цифры и знаки _ . -'],
  ])('rejects the login "%s"', (login, error) => {
    expect(errorOf(loginRules, login)).toBe(error);
  });

  it.each(['Secret1!', 'Пароль-1', `A1!${'a'.repeat(61)}`, 'Ab 123'])('accepts the password "%s"', (password) => {
    expect(errorOf(newPasswordRules, password)).toBeUndefined();
  });

  it.each(['Aa1!b', `A1!${'a'.repeat(62)}`, 'secret1!', 'Secret!!', 'Secret12'])(
    'rejects the password "%s"',
    (password) => {
      expect(errorOf(newPasswordRules, password)).toBe('Выполнены не все требования');
    },
  );

  it.each(['Ян', 'Ёж_1', 'Anna-Мария 2.0', 'a'.repeat(24), 'Лиса '])('accepts the nickname "%s"', (nickname) => {
    expect(errorOf(nicknameRules, nickname)).toBeUndefined();
  });

  it.each([
    ['', 'Не меньше 2 символов'],
    ['   ', 'Не меньше 2 символов'],
    ['Я', 'Не меньше 2 символов'],
    ['a'.repeat(25), 'Не больше 24 символов'],
    ['Лис🦊', 'Только буквы, цифры и знаки _ . -'],
    ['Белый  лис', 'Уберите лишние пробелы'],
  ])('rejects the nickname "%s"', (nickname, error) => {
    expect(errorOf(nicknameRules, nickname)).toBe(error);
  });
});
