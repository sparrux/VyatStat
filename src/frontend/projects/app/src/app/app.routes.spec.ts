import { Location } from '@angular/common';
import { HttpBackend, HttpResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { of } from 'rxjs';

import { routes } from './app.routes';
import { Session, User } from './core/auth/session';

const noEvents = { items: [], page: 1, pageSize: 20, totalCount: 0 };

describe('Pages', () => {
  let harness: RouterTestingHarness;

  const screenIsWide = () => {
    vi.stubGlobal('matchMedia', (query: string) =>
      Object.assign(new EventTarget(), {
        media: query,
        matches: query.includes('width'),
        addListener: () => undefined,
        removeListener: () => undefined,
      }),
    );
  };
  const open = async (url: string) => {
    harness = await RouterTestingHarness.create(url);
  };
  const page = () => harness.fixture.nativeElement as HTMLElement;
  const address = () => TestBed.inject(Location).path();
  const button = (name: string) => {
    const found = [...document.querySelectorAll('button')].find(
      (item) => item.ariaLabel === name || item.textContent.trim() === name,
    );
    if (!found) {
      throw new Error(`There is no button "${name}"`);
    }
    return found;
  };
  const click = async (element: HTMLElement) => {
    element.click();
    await harness.fixture.whenStable();
  };

  beforeEach(() => {
    localStorage.clear();
    screenIsWide();
    const user = signal<User | null>({ id: 'user-1', login: 'sever.k', nickname: 'Север' });
    const session: Partial<Session> = {
      user,
      load: () => Promise.resolve(user()),
      logOut: () => {
        user.set(null);
        return Promise.resolve();
      },
    };
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        { provide: Session, useValue: session },
        { provide: HttpBackend, useValue: { handle: () => of(new HttpResponse({ body: noEvents })) } },
      ],
    });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it.each([
    ['/login', 'Вход'],
    ['/register#code=secret', 'Регистрация'],
  ])('shows %s without the button of the user', async (url, title) => {
    await open(url);

    expect(page().querySelector('h3')?.textContent).toBe(title);
    expect(page().querySelector('app-user-button')).toBeNull();
  });

  it.each(['/unknown', '/events', '/events/forest-camp/members'])('opens the workspace instead of %s', async (url) => {
    await open(url);

    expect(address()).toBe('');
    expect(page().querySelector('app-workspace-page')).not.toBeNull();
  });

  it('switches the theme and offers the other one', async () => {
    await open('/');
    await click(button('Меню пользователя'));

    await click(button('Тёмная тема'));

    expect(document.documentElement.dataset['theme']).toBe('dark');
    expect(button('Светлая тема')).toBeDefined();
  });

  it('opens the sign-in page after the exit', async () => {
    await open('/');
    await click(button('Меню пользователя'));

    await click(button('Выйти'));
    await vi.waitFor(() => {
      expect(address()).toBe('/login');
    });
  });
});
