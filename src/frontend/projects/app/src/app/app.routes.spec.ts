import { Location } from '@angular/common';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { routes } from './app.routes';
import { Session, User } from './core/auth/session';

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
      providers: [provideRouter(routes, withComponentInputBinding()), { provide: Session, useValue: session }],
    });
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

  describe('form', () => {
    const type = async (name: string) => {
      const field = page().querySelector<HTMLInputElement>('app-event-form input');
      if (!field) {
        throw new Error('The form is not open');
      }
      field.value = name;
      field.dispatchEvent(new Event('input', { bubbles: true }));
      await harness.fixture.whenStable();
    };
    const question = () => document.querySelector('[role=alertdialog] h2')?.textContent;
    const headingBecomes = (text: string) =>
      vi.waitFor(async () => {
        await harness.fixture.whenStable();
        expect(heading()).toBe(text);
      });

    it('creates a draft and opens it', async () => {
      await open('/');
      await click(button('Создать'));
      await type('Ночной выход');

      await click(button('Сохранить'));
      await headingBecomes('Ночной выход');

      expect(address()).toMatch(/^\/events\/.+/);
      expect(page().querySelector('vyat-badge')?.textContent.trim()).toBe('Черновик');
      expect(button('Опубликовать')).toBeDefined();
    });

    it('shows the errors instead of saving', async () => {
      await open('/');
      await click(button('Создать'));

      await click(button('Сохранить'));

      expect(heading()).toBe('Новое мероприятие');
      expect(page().querySelector('.note.error')?.textContent.trim()).toBe('Введите название');
    });

    it('asks about the changes when another event is selected', async () => {
      await open('/events/meeting');
      await click(button('Действия мероприятия'));
      await click(button('Редактировать'));
      await type('Общий сбор');

      const stopped = harness.navigateByUrl('/events/topography');
      await vi.waitFor(() => {
        expect(question()).toBe('Сохранить изменения?');
      });
      await click(button('Остаться'));
      await stopped;
      expect(heading()).toBe('Редактирование');

      const left = harness.navigateByUrl('/events/topography');
      await vi.waitFor(() => {
        expect(question()).toBe('Сохранить изменения?');
      });
      await click(button('Не сохранять'));
      await left;
      expect(heading()).toBe('Занятие по топографии');

      await harness.navigateByUrl('/events/meeting');
      expect(heading()).toBe('Собрание организаторов');
    });

    it('closes without a question when nothing is changed', async () => {
      await open('/events/meeting');
      await click(button('Действия мероприятия'));
      await click(button('Редактировать'));

      await click(button('Отмена'));

      expect(heading()).toBe('Собрание организаторов');
    });
  });

  describe('actions', () => {
    it('sends an application and withdraws it', async () => {
      await open('/events/topography');

      await click(button('Участвовать'));
      await vi.waitFor(() => {
        expect(button('Отозвать')).toBeDefined();
      });
      expect(page().textContent).toContain('Ждёт решения');

      await click(button('Отозвать'));
      await vi.waitFor(() => {
        expect(button('Участвовать')).toBeDefined();
      });
    });

    it('does not publish an event that starts in the past', async () => {
      await open('/events/late-draft');

      await click(button('Опубликовать'));

      expect(page().querySelector('[role=alert]')?.textContent).toContain('дата начала уже прошла');
    });

    it('returns to the nearest event after deleting', async () => {
      await open('/events/meeting');
      await click(button('Действия мероприятия'));
      await click(button('Удалить'));
      await vi.waitFor(() => {
        expect(document.querySelector('[role=alertdialog]')).not.toBeNull();
      });

      await click(button('Удалить'));

      await vi.waitFor(() => {
        expect(address()).toBe('');
        expect(heading()).toBe('Лесной лагерь');
      });
    });
  });

  describe('members', () => {
    const question = () => document.querySelector('[role=alertdialog] h2')?.textContent;
    const members = () => page().querySelector('app-event-members')?.textContent ?? '';
    const openMembers = async (url: string) => {
      await open(url);
      await vi.waitFor(() => {
        expect(members()).toMatch(/\d+ участник/);
      });
    };

    it('are removed only after a confirmation', async () => {
      await openMembers('/events/rafting');
      const before = page().querySelector('app-event-members h2')?.textContent;

      await click(button('Изменить: Мята'));
      await click(button('Удалить из мероприятия'));
      await vi.waitFor(() => {
        expect(question()).toBe('Удалить из мероприятия: Мята?');
      });
      await click(button('Не удалять'));
      expect(members()).toContain('Мята');

      await click(button('Удалить из мероприятия'));
      await vi.waitFor(() => {
        expect(question()).toBeDefined();
      });
      await click(button('Удалить'));
      await vi.waitFor(() => {
        expect(members()).not.toContain('Мята');
      });

      const title = page().querySelector('app-event-members h2');
      expect(title?.textContent).not.toBe(before);
      expect(document.querySelector('app-member-card')).toBeNull();
      await vi.waitFor(() => {
        expect(document.activeElement).toBe(title);
      });
    });

    it('appear when their applications are approved', async () => {
      await openMembers('/events/rafting');
      const total = () => parseInt(page().querySelector('app-event-members h2')?.textContent ?? '');
      const before = total();

      await click(button('Действия мероприятия. Заявки: 4'));
      await click(button('Заявки4'));
      const approve = [...document.querySelectorAll('button')].find((item) =>
        item.ariaLabel?.startsWith('Подтвердить'),
      );
      await click(approve ?? button('Подтвердить'));

      await vi.waitFor(() => {
        expect(total()).toBe(before + 1);
      });
      expect(document.querySelector('app-event-registrations [role=tab]')?.textContent).toContain('3');
    });
  });

  it('deletes a role only after a confirmation', async () => {
    await open('/events/rafting');
    // The number of applications comes together with the roles
    const menu = await vi.waitFor(() => button('Действия мероприятия. Заявки: 4'));
    await click(menu);
    await click(button('Роли и права'));

    await click(button('ПоварБез прав'));
    await click(button('Удалить роль'));
    await vi.waitFor(() => {
      expect(document.querySelector('[role=alertdialog] h2')?.textContent).toBe('Удалить роль «Повар»?');
    });
    await click(button('Удалить'));

    await vi.waitFor(() => {
      expect(document.querySelector('app-role-form')).toBeNull();
    });
    expect(document.querySelector('app-event-roles')?.textContent).not.toContain('Повар');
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
