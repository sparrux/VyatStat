import { Location } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { routes } from './app.routes';
import { Session } from './core/auth/session';

describe('Pages of the user', () => {
  let harness: RouterTestingHarness;
  let session: Session;

  const open = async (url: string) => {
    harness = await RouterTestingHarness.create(url);
  };
  const address = () => TestBed.inject(Location).path();
  const arrivesAt = async (url: string) => {
    await vi.waitFor(() => {
      expect(address()).toBe(url);
    });
    // The address changes before the page is drawn
    await harness.fixture.whenStable();
  };
  const texts = (selector: string) =>
    [...document.querySelectorAll(selector)].map((element) => element.textContent.trim());
  const find = (selector: string, name: string) => {
    const found = [...document.querySelectorAll<HTMLElement>(selector)].find((element) => {
      const label = element.id && document.querySelector(`label[for="${element.id}"]`);
      return [element.ariaLabel, element.textContent.trim(), label && label.textContent.trim()].includes(name);
    });
    if (!found) {
      throw new Error(`There is no "${name}"`);
    }
    return found;
  };
  const type = async (name: string, value: string) => {
    const field = find('input', name) as HTMLInputElement;
    field.value = value;
    field.dispatchEvent(new Event('input', { bubbles: true }));
    await harness.fixture.whenStable();
  };
  const press = async (name: string) => {
    find('button', name).click();
    await harness.fixture.whenStable();
  };
  const openProfile = async () => {
    await press('Меню пользователя');
    await press('Профиль');
  };

  beforeEach(() => {
    vi.stubGlobal('matchMedia', (media: string) =>
      Object.assign(new EventTarget(), {
        media,
        matches: false,
        addListener: () => undefined,
        removeListener: () => undefined,
      }),
    );
    TestBed.configureTestingModule({ providers: [provideRouter(routes, withComponentInputBinding())] });
    session = TestBed.inject(Session);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  describe('sign-in', () => {
    beforeEach(() => {
      session.logOut();
    });

    it('returns a guest to the page they came for', async () => {
      await open('/events/winter-hike');
      expect(address()).toBe('/login?returnUrl=%2Fevents%2Fwinter-hike');

      await type('Логин', 'sever.k');
      await type('Пароль', 'Secret-1');
      await press('Войти');

      await arrivesAt('/events/winter-hike');
    });

    it('asks to fill in the empty fields and does not send them', async () => {
      const logIn = vi.spyOn(session, 'logIn');
      await open('/login');

      await press('Войти');

      expect(texts('.note.error')).toEqual(['Введите логин', 'Введите пароль']);
      expect(document.activeElement).toBe(find('input', 'Логин'));
      expect(logIn).not.toHaveBeenCalled();
    });

    it('tells about a wrong password and lets send the same one again', async () => {
      const logIn = vi.spyOn(session, 'logIn');
      await open('/login');
      await type('Логин', 'sever.k');
      await type('Пароль', 'Wrong-1');

      await press('Войти');
      await vi.waitFor(() => {
        expect(texts('[role=alert]')[0]).toContain('Неверный логин или пароль');
      });
      await press('Войти');

      expect(logIn).toHaveBeenCalledTimes(2);
    });
  });

  describe('registration', () => {
    beforeEach(() => {
      session.logOut();
    });

    it('is closed without a code', async () => {
      await open('/register');

      expect(texts('h3')).toEqual(['Регистрация только по приглашению']);
      expect(document.querySelector('form')).toBeNull();
    });

    it('sends the code from the link and asks for the name', async () => {
      const register = vi.spyOn(session, 'register');
      await open('/register#code=a-b_c');
      await type('Логин', ' new.user ');
      await type('Пароль', 'Secret-1');
      expect(document.querySelectorAll('app-password-requirements .met')).toHaveLength(4);

      await press('Зарегистрироваться');
      await arrivesAt('/welcome/say-my-name');
      expect(register).toHaveBeenCalledExactlyOnceWith('a-b_c', 'new.user', 'Secret-1');

      await type('Ваше имя', 'Лиса ');
      await press('Сохранить имя');
      await arrivesAt('');
      expect(session.user()).toEqual({ login: 'new.user', nickname: 'Лиса' });
    });

    it('shows a taken login under the field', async () => {
      await open('/register#code=secret');
      await type('Логин', 'sever.k');
      await type('Пароль', 'Secret-1');

      await press('Зарегистрироваться');

      await vi.waitFor(() => {
        expect(texts('.note.error')).toEqual(['Этот логин уже занят']);
      });
    });

    it('asks for a new link when the code does not work', async () => {
      await open('/register#code=wrong');
      await type('Логин', 'new.user');
      await type('Пароль', 'Secret-1');

      await press('Зарегистрироваться');

      await vi.waitFor(() => {
        expect(texts('[role=alert]')[0]).toContain('Попросите у организатора новую ссылку');
      });
    });
  });

  describe('name', () => {
    it('is asked before any page of the site', async () => {
      await session.logIn('newcomer', 'Secret-1');

      await open('/events/forest-camp');
      expect(address()).toBe('/welcome/say-my-name?returnUrl=%2Fevents%2Fforest-camp');

      await type('Ваше имя', 'Лиса');
      await press('Сохранить имя');
      await arrivesAt('/events/forest-camp');
    });

    it('is not asked twice', async () => {
      await open('/welcome/say-my-name');

      expect(address()).toBe('');
    });

    it('is not asked from a guest', async () => {
      session.logOut();

      await open('/welcome/say-my-name');

      expect(address()).toBe('/login');
    });
  });

  describe('profile', () => {
    it('offers to save only a changed nickname', async () => {
      await open('/');
      await openProfile();
      expect(texts('app-profile button')).toEqual(['Сменить пароль']);

      await type('Никнейм', 'Юг');
      await press('Сохранить');

      await vi.waitFor(() => {
        expect(texts('app-profile .note')).toContain('Никнейм сохранён');
      });
      expect(session.user()?.nickname).toBe('Юг');
      expect(texts('app-profile button')).toEqual(['Сменить пароль']);
    });

    it('changes the password in place', async () => {
      await open('/');
      await openProfile();
      await press('Сменить пароль');
      await type('Текущий пароль', 'Wrong-1');
      await type('Новый пароль', 'Secret-2');
      await press('Сменить');
      await vi.waitFor(() => {
        expect(texts('.note.error')).toEqual(['Неверный текущий пароль']);
      });

      await type('Текущий пароль', 'Secret-1');
      await press('Сменить');

      await vi.waitFor(() => {
        expect(texts('app-profile [role=status]')).toEqual([
          'Пароль изменён, на других устройствах нужно войти заново',
        ]);
      });
      expect(document.querySelector('app-change-password')).toBeNull();
      expect(document.activeElement).toBe(find('button', 'Сменить пароль'));
    });
  });
});
