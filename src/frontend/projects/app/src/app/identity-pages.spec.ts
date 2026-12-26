import { Location } from '@angular/common';
import {
  HttpBackend,
  HttpErrorResponse,
  HttpEvent,
  HttpRequest,
  HttpResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { defer, mergeMap, Observable, of, throwError } from 'rxjs';

import { App } from './app';
import { routes } from './app.routes';
import { apiInterceptor } from './core/api-interceptor';
import { Session, User } from './core/auth/session';
import { Connection } from './core/connection/connection';

const PASSWORD = 'Secret-1';
const sever: User = { id: 'user-1', login: 'sever.k', nickname: 'Север' };

/** Answers as the Identity module does; every request with a body lands in `sent`. */
class FakeApi extends HttpBackend {
  user: User | null = sever;
  online = true;
  /** The next request that changes something is refused so. */
  refusal: { status: number; code: string } | null = null;
  readonly sent: { url: string; body: unknown }[] = [];

  handle(request: HttpRequest<unknown>): Observable<HttpEvent<unknown>> {
    return defer(() => Promise.resolve(this.answer(request))).pipe(
      mergeMap((answer) => (answer instanceof HttpErrorResponse ? throwError(() => answer) : of(answer))),
    );
  }

  private answer({ method, url, body }: HttpRequest<unknown>): HttpResponse<unknown> | HttpErrorResponse {
    if (!this.online) {
      return new HttpErrorResponse({ status: 0, url });
    }
    if (method !== 'GET') {
      this.sent.push({ url, body });
      if (this.refusal) {
        const { status, code } = this.refusal;
        this.refusal = null;
        return this.refuse(status, code);
      }
    }
    const data = body as Record<string, string>;
    switch (`${method} ${url}`) {
      case 'GET /api/auth/antiforgery':
        return new HttpResponse({ status: 204 });
      case 'POST /api/auth/login':
        if (data['password'] !== PASSWORD) {
          return this.refuse(401, 'Identity.Session.InvalidCredentials');
        }
        this.user = { ...sever, login: data['login'], nickname: 'Север' };
        return new HttpResponse({ status: 204 });
      case 'POST /api/auth/register':
        if (data['inviteCode'] === 'wrong') {
          return this.refuse(403, 'Identity.Registration.InviteInvalid');
        }
        if (data['login'] === sever.login) {
          return this.refuse(409, 'Identity.Login.Taken');
        }
        this.user = { ...sever, login: data['login'], nickname: null };
        return new HttpResponse({ status: 204 });
    }
    if (!this.user) {
      return this.refuse(401, 'Common.Unauthorized');
    }
    switch (`${method} ${url}`) {
      case 'GET /api/users/me':
        return new HttpResponse({ body: this.user });
      case 'PUT /api/users/me':
        this.user = { ...this.user, nickname: data['nickname'] };
        return new HttpResponse({ status: 204 });
      case 'POST /api/users/me/change-password':
        return data['currentPassword'] === PASSWORD
          ? new HttpResponse({ status: 204 })
          : this.refuse(400, 'Common.Validation', [
              { field: 'currentPassword', code: 'Identity.Password.CurrentInvalid', params: {} },
            ]);
      case 'POST /api/auth/logout':
        this.user = null;
        return new HttpResponse({ status: 204 });
    }
    // The workspace behind the pages of the user is empty
    if (url === '/api/events') {
      return new HttpResponse({ body: { items: [], page: 1, pageSize: 20, totalCount: 0 } });
    }
    if (url.startsWith('/api/events/')) {
      return this.refuse(404, 'Events.Event.NotFound');
    }
    throw new Error(`Unexpected request ${method} ${url}`);
  }

  private refuse(status: number, code: string, errors: readonly object[] = []): HttpErrorResponse {
    return new HttpErrorResponse({ status, error: { status, code, errors } });
  }
}

describe('Pages of the user', () => {
  let harness: RouterTestingHarness;
  let session: Session;
  let api: FakeApi;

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
    api = new FakeApi();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        provideHttpClient(withInterceptors([apiInterceptor])),
        { provide: HttpBackend, useValue: api },
      ],
    });
    session = TestBed.inject(Session);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  describe('sign-in', () => {
    beforeEach(() => {
      api.user = null;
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
      await open('/login');

      await press('Войти');

      expect(texts('.note.error')).toEqual(['Введите логин', 'Введите пароль']);
      expect(document.activeElement).toBe(find('input', 'Логин'));
      expect(api.sent).toEqual([]);
    });

    it('tells about a wrong password and lets send the same one again', async () => {
      await open('/login');
      await type('Логин', 'sever.k');
      await type('Пароль', 'Wrong-1');

      await press('Войти');
      await vi.waitFor(() => {
        expect(texts('[role=alert]')[0]).toContain('Неверный логин или пароль');
      });
      await press('Войти');

      await vi.waitFor(() => {
        expect(api.sent).toHaveLength(2);
      });
    });
  });

  describe('registration', () => {
    beforeEach(() => {
      api.user = null;
    });

    it('is closed without a code', async () => {
      await open('/register');

      expect(texts('h3')).toEqual(['Регистрация только по приглашению']);
      expect(document.querySelector('form')).toBeNull();
    });

    it('sends the code from the link and asks for the name', async () => {
      await open('/register#code=a-b_c');
      await type('Логин', ' new.user ');
      await type('Пароль', 'Secret-1');
      expect(document.querySelectorAll('app-password-requirements .met')).toHaveLength(4);

      await press('Зарегистрироваться');
      await arrivesAt('/welcome/say-my-name');
      expect(api.sent).toEqual([
        {
          url: '/api/auth/register',
          body: { inviteCode: 'a-b_c', login: 'new.user', password: PASSWORD, email: null },
        },
      ]);

      await type('Ваше имя', 'Лиса ');
      await press('Сохранить имя');
      await arrivesAt('');
      expect(session.user()).toEqual({ id: 'user-1', login: 'new.user', nickname: 'Лиса' });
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
      api.user = { ...sever, nickname: null };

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
      api.user = null;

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

    it('shows a nickname changed on another device, but keeps the one that is being typed', async () => {
      await open('/');
      await openProfile();
      const field = () => (find('input', 'Никнейм') as HTMLInputElement).value;
      api.user = { ...sever, nickname: 'Восток' };
      await session.refresh();
      await harness.fixture.whenStable();
      expect(field()).toBe('Восток');

      await type('Никнейм', 'Юг');
      api.user = { ...sever, nickname: 'Запад' };
      await session.refresh();
      await harness.fixture.whenStable();

      expect(session.user()?.nickname).toBe('Запад');
      expect(field()).toBe('Юг');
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

  describe('refusals', () => {
    it('leads to the sign-in and back when the session has ended', async () => {
      await open('/events/forest-camp');
      await openProfile();
      await type('Никнейм', 'Юг');
      api.user = null;

      await press('Сохранить');
      await arrivesAt('/login?returnUrl=%2Fevents%2Fforest-camp');
      expect(session.user()).toBeNull();

      await type('Логин', 'sever.k');
      await type('Пароль', PASSWORD);
      await press('Войти');
      await arrivesAt('/events/forest-camp');
    });

    it('leads to the sign-in when an update finds that the session has ended', async () => {
      await open('/events/forest-camp');
      api.user = null;

      await session.refresh();

      await arrivesAt('/login?returnUrl=%2Fevents%2Fforest-camp');
      expect(session.user()).toBeNull();
    });

    it('does not sign the user in again with an answer that is late', async () => {
      await open('/events/forest-camp');
      const refreshed = session.refresh();
      session.end();

      await refreshed;

      expect(session.user()).toBeNull();
    });

    it('does not ask about an unsaved form when the session has ended', async () => {
      await open('/events/forest-camp');
      await press('Создать');
      await type('Название', 'Ночной выход');
      api.user = null;

      await expect(session.saveNickname('Юг')).rejects.toThrow();

      await arrivesAt('/login?returnUrl=%2Fevents%2Fforest-camp');
      expect(document.querySelector('[role=alertdialog]')).toBeNull();
    });

    it('leads to the page with the name when the API has no nickname', async () => {
      await open('/events/forest-camp');
      api.refusal = { status: 403, code: 'Identity.Nickname.NotGiven' };

      await expect(session.saveNickname('Юг')).rejects.toThrow();

      await arrivesAt('/welcome/say-my-name?returnUrl=%2Fevents%2Fforest-camp');
    });

    it('shows an unexpected error next to the button and lets try again', async () => {
      await open('/');
      await openProfile();
      await type('Никнейм', 'Юг');
      api.refusal = { status: 500, code: 'Common.Unexpected' };

      await press('Сохранить');
      await vi.waitFor(() => {
        expect(texts('app-profile [role=alert]')).toEqual(['Не получилось. Попробуйте ещё раз']);
      });

      await press('Сохранить');
      await vi.waitFor(() => {
        expect(session.user()?.nickname).toBe('Юг');
      });
      expect(texts('app-profile [role=alert]')).toEqual(['']);
    });

    it('signs out when the session has already ended', async () => {
      await open('/events/forest-camp');
      api.user = null;

      await press('Меню пользователя');
      await press('Выйти');

      await vi.waitFor(() => {
        expect(session.user()).toBeNull();
      });
      expect(address()).toBe('/login');
    });
  });

  describe('without the connection', () => {
    const notice = () => texts('vyat-notice')[0];
    const showsNotice = (text: string) =>
      vi.waitFor(() => {
        expect(notice()).toContain(text);
      });
    // The message belongs to the application, not to a page
    const openSite = (url: string) => {
      const site = TestBed.createComponent(App);
      document.body.append(site.nativeElement as HTMLElement);
      void TestBed.inject(Router).navigateByUrl(url);
    };

    it('waits for the first answer and then opens the page', async () => {
      api.online = false;
      openSite('/events/forest-camp');
      await showsNotice('Нет связи с сервером');
      expect(document.querySelector('app-workspace-page')).toBeNull();

      api.online = true;
      find('button', 'Повторить').click();

      await vi.waitFor(() => {
        expect(document.querySelector('app-workspace-page')).not.toBeNull();
      });
      expect(notice()).toBe('');
    });

    it('checks the connection by itself', async () => {
      openSite('/');
      await vi.waitFor(() => {
        expect(session.user()).not.toBeNull();
      });
      vi.useFakeTimers();
      try {
        api.online = false;
        await expect(session.saveNickname('Юг')).rejects.toThrow();
        const { lost } = TestBed.inject(Connection);
        expect(lost()).toBe(true);

        api.online = true;
        await vi.advanceTimersByTimeAsync(5000);

        expect(lost()).toBe(false);
      } finally {
        vi.useRealTimers();
      }
    });

    it('stays signed in when the exit has failed', async () => {
      openSite('/events/forest-camp');
      await vi.waitFor(() => find('button', 'Меню пользователя'));
      find('button', 'Меню пользователя').click();
      const exit = await vi.waitFor(() => find('button', 'Выйти'));
      api.online = false;

      exit.click();

      await showsNotice('Нет связи с сервером');
      await vi.waitFor(() => {
        expect(address()).toBe('/events/forest-camp');
      });
      expect(session.user()).not.toBeNull();
    });
  });
});
