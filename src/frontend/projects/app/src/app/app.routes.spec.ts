import { Location } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { routes } from './app.routes';

describe('Pages', () => {
  const scrolled = vi.fn();
  let harness: RouterTestingHarness;

  const screenIs = (wide: boolean) => {
    vi.stubGlobal('matchMedia', (query: string) =>
      Object.assign(new EventTarget(), {
        media: query,
        matches: wide && query.includes('width'),
        addListener: () => undefined,
        removeListener: () => undefined,
      }),
    );
  };
  const open = async (url: string) => {
    harness = await RouterTestingHarness.create(url);
  };
  const page = () => harness.fixture.nativeElement as HTMLElement;
  const heading = () => page().querySelector('h1')?.textContent;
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
    screenIs(true);
    scrolled.mockClear();
    // jsdom has no layout, so it does not scroll
    Element.prototype.scrollIntoView = scrolled;
    TestBed.configureTestingModule({ providers: [provideRouter(routes, withComponentInputBinding())] });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    Reflect.deleteProperty(Element.prototype, 'scrollIntoView');
  });

  it('shows the nearest event of the user', async () => {
    await open('/');

    expect(heading()).toBe('Лесной лагерь');
    expect(page().querySelector('app-user-button')).not.toBeNull();
  });

  it('shows the event from the address', async () => {
    await open('/events/forest-camp');

    expect(heading()).toBe('Лесной лагерь');
  });

  it('offers to create an event when there is nothing to show', async () => {
    await open('/events/unknown');
    expect(page().textContent).toContain('Ближайших мероприятий нет');

    await click(button('Создать мероприятие'));
    expect(heading()).toBe('Новое мероприятие');

    await click(button('Отмена'));
    expect(page().textContent).toContain('Ближайших мероприятий нет');
  });

  it('keeps the page when another event is selected', async () => {
    await open('/');
    const workspace = page().querySelector('app-workspace-page');

    await harness.navigateByUrl('/events/winter-hike');

    expect(heading()).toBe('Зимний поход');
    expect(page().querySelector('app-workspace-page')).toBe(workspace);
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

  it('puts the members into a tab on a phone', async () => {
    screenIs(false);

    await open('/events/forest-camp');

    expect([...page().querySelectorAll('[role=tab]')].map((tab) => tab.textContent.trim())).toEqual([
      'Описание',
      'Участники',
    ]);
  });

  it('scrolls to the event opened by a link on a phone, but not to the next one', async () => {
    screenIs(false);
    await open('/events/forest-camp');
    expect(scrolled).toHaveBeenCalledOnce();

    await harness.navigateByUrl('/events/winter-hike');

    expect(scrolled).toHaveBeenCalledOnce();
  });

  it('does not scroll on a phone without the link of an event', async () => {
    screenIs(false);

    await open('/');

    expect(scrolled).not.toHaveBeenCalled();
  });

  it('does not scroll on a desktop', async () => {
    await open('/events/forest-camp');

    expect(scrolled).not.toHaveBeenCalled();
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
