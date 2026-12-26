import { Location } from '@angular/common';
import { HttpBackend } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Routes, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { Session, User } from '../../../core/auth/session';
import { MainLayout } from '../../../core/layout/main-layout';
import { SampleApi } from '../data-access/testing/sample-api';
import { SampleState } from '../data-access/testing/sample-state';
import { eventsRoutes } from './events.routes';

const routes: Routes = [{ path: '', component: MainLayout, children: eventsRoutes }];

describe('WorkspacePage', () => {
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
    await loaded();
  };
  const loaded = () =>
    vi.waitFor(async () => {
      await harness.fixture.whenStable();
      expect(page().querySelector('.event.loading')).toBeNull();
    });
  const goTo = async (url: string) => {
    await harness.navigateByUrl(url);
    await loaded();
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
    const user = signal<User | null>({ id: 'Север', login: 'sever.k', nickname: 'Север' });
    const session: Partial<Session> = {
      user,
      load: () => Promise.resolve(user()),
      refresh: () => Promise.resolve(),
    };
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        { provide: Session, useValue: session },
        SampleApi,
        { provide: HttpBackend, useExisting: SampleApi },
      ],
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

  it('puts the nearest event into the address without another step of the history', async () => {
    const replace = vi.spyOn(TestBed.inject(Location), 'replaceState');
    const push = vi.spyOn(TestBed.inject(Location), 'go');
    await open('/');

    await vi.waitFor(() => {
      expect(address()).toBe('/events/forest-camp');
    });

    expect(replace).toHaveBeenCalledWith('/events/forest-camp', '', expect.anything());
    expect(push.mock.calls.map(([url]) => url)).not.toContain('/events/forest-camp');
    // The event is not read again because of the address
    expect(TestBed.inject(SampleApi).requests.filter((url) => url === '/api/events/forest-camp')).toHaveLength(1);
  });

  it('does not touch the address while a form is open', async () => {
    const all = TestBed.inject(SampleState).events();
    TestBed.inject(SampleState).events.set([]);
    await open('/');
    await click(button('Создать мероприятие'));
    TestBed.inject(SampleState).events.set(all);

    document.dispatchEvent(new Event('visibilitychange'));
    await vi.waitFor(() => {
      expect(TestBed.inject(SampleApi).requests).toContain('/api/events/forest-camp');
    });
    await harness.fixture.whenStable();
    expect(address()).toBe('');
    expect(heading()).toBe('Новое мероприятие');

    await click(button('Отмена'));
    await vi.waitFor(() => {
      expect(address()).toBe('/events/forest-camp');
    });
  });

  it('shows the event from the address', async () => {
    await open('/events/forest-camp');

    expect(heading()).toBe('Лесной лагерь');
  });

  it('offers to create an event when there is nothing to show', async () => {
    TestBed.inject(SampleState).events.set([]);
    await open('/');
    expect(page().textContent).toContain('Ближайших мероприятий нет');

    await click(button('Создать мероприятие'));
    expect(heading()).toBe('Новое мероприятие');

    await click(button('Отмена'));
    expect(page().textContent).toContain('Ближайших мероприятий нет');
  });

  it('tells about an event that is not available and leads to the nearest one', async () => {
    await open('/events/unknown');
    expect(page().textContent).toContain('Мероприятие недоступно');

    await click(page().querySelector<HTMLElement>('.nothing a') ?? page());

    await vi.waitFor(async () => {
      await harness.fixture.whenStable();
      expect(address()).toBe('/events/forest-camp');
      expect(heading()).toBe('Лесной лагерь');
    });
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

    it('stays with its changes when the server refuses, also on leaving', async () => {
      await open('/events/meeting');
      await click(button('Действия мероприятия'));
      await click(button('Редактировать'));
      await type('Общий сбор');
      const refusal = { status: 403, code: 'Events.Event.Forbidden' };
      TestBed.inject(SampleApi).refusals.push(refusal, refusal);

      await click(button('Сохранить'));
      await vi.waitFor(() => {
        expect(page().querySelector('app-event-form [role=alert]')?.textContent).toContain('больше нет прав');
      });

      const stopped = harness.navigateByUrl('/events/topography');
      await vi.waitFor(() => {
        expect(question()).toBe('Сохранить изменения?');
      });
      await click(document.querySelector<HTMLElement>('[role=alertdialog] button') ?? page());
      await stopped;

      expect(address()).toBe('/events/meeting');
      expect(heading()).toBe('Редактирование');
      expect(page().querySelector<HTMLInputElement>('app-event-form input')?.value).toBe('Общий сбор');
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
      await loaded();
      expect(heading()).toBe('Занятие по топографии');

      await goTo('/events/meeting');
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

    it('tells why the server has refused and shows the event as it is now', async () => {
      await open('/events/topography');
      TestBed.inject(SampleState).changeEvent('topography', { registrationIsOpen: false });
      TestBed.inject(SampleApi).refusals.push({ status: 409, code: 'Events.Registration.Closed' });

      await click(button('Участвовать'));

      await vi.waitFor(() => {
        expect(page().querySelector('.event [role=alert]')?.textContent).toContain('Регистрация уже закрыта');
      });
      expect(page().querySelector('.closed')).not.toBeNull();
    });

    it('stays on the page of an event that has been deleted by someone else', async () => {
      await open('/events/topography');
      TestBed.inject(SampleState).events.update((all) => all.filter(({ id }) => id !== 'topography'));

      await click(button('Участвовать'));

      await vi.waitFor(() => {
        expect(page().textContent).toContain('Мероприятие недоступно');
      });
      expect(address()).toBe('/events/topography');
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
        expect(address()).toBe('/events/forest-camp');
        expect(heading()).toBe('Лесной лагерь');
      });
    });
  });

  it('shows an action with the event in the search too', async () => {
    const found = () =>
      [...page().querySelectorAll('app-event-search li button')].map((row) => row.textContent).join('\n');
    await open('/events/topography');
    await click(page().querySelector<HTMLElement>('app-event-search input') ?? page());
    const applied = [...page().querySelectorAll<HTMLElement>('app-event-search [role=radio], app-event-search label')];
    await click(applied.find(({ textContent }) => textContent.trim() === 'Мои заявки') ?? button('Мои заявки'));
    await vi.waitFor(async () => {
      await harness.fixture.whenStable();
      expect(found()).toContain('Первая помощь: практика');
      expect(found()).not.toContain('Занятие по топографии');
    });

    await click(button('Участвовать'));

    await vi.waitFor(async () => {
      await harness.fixture.whenStable();
      expect(found()).toContain('Занятие по топографии');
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

    it('tell in their card why the server has refused', async () => {
      await openMembers('/events/rafting');
      await click(button('Изменить: Мята'));
      TestBed.inject(SampleApi).refusals.push({ status: 403, code: 'Events.Event.Forbidden' });

      await click(button('Удалить из мероприятия'));
      await vi.waitFor(() => {
        expect(question()).toBeDefined();
      });
      await click(button('Удалить'));

      await vi.waitFor(() => {
        expect(document.querySelector('app-member-card [role=alert]')?.textContent).toContain('больше нет прав');
      });
      expect(members()).toContain('Мята');
    });

    it('cannot be changed any more by a user who has given up the right to it', async () => {
      await openMembers('/events/forest-camp');
      await click(button('Изменить: Север'));
      const role = (name: string) =>
        [...document.querySelectorAll('app-member-card vyat-checkbox')]
          .find(({ textContent }) => textContent.trim().startsWith(name))
          ?.querySelector<HTMLElement>('input');
      await click(role('Участник') ?? page());
      await click(role('Организатор') ?? page());

      await click(button('Сохранить'));

      await vi.waitFor(() => {
        expect(document.querySelector('app-member-card')).toBeNull();
        expect(document.activeElement).toBe(page().querySelector('app-event-members h2'));
      });
      expect(page().querySelector('app-event-members button')).toBeNull();
    });
  });

  it('returns to the list of roles when the open one has been deleted by someone else', async () => {
    await open('/events/rafting');
    await click(await vi.waitFor(() => button('Действия мероприятия. Заявки: 4')));
    await click(button('Роли и права'));
    await click(button('ПоварБез прав'));
    TestBed.inject(SampleState).changePeople('rafting', ({ roles }) => ({
      roles: roles.filter(({ id }) => id !== 'cook'),
    }));
    TestBed.inject(SampleApi).refusals.push({ status: 404, code: 'Events.Role.NotFound' });

    await click(document.querySelector<HTMLElement>('app-role-form input[type=checkbox]') ?? page());
    await click(button('Сохранить'));

    await vi.waitFor(() => {
      expect(document.querySelector('app-role-form')).toBeNull();
    });
    expect(document.querySelector('.cdk-overlay-container h2')?.textContent.trim()).toBe('Роли и права');
    expect(document.querySelector('app-event-roles')?.textContent).not.toContain('Повар');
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

  describe('updating', () => {
    const state = () => TestBed.inject(SampleState);
    const returnToTab = () => {
      vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('visible');
      document.dispatchEvent(new Event('visibilitychange'));
    };
    const eventually = (check: () => void) =>
      vi.waitFor(async () => {
        await harness.fixture.whenStable();
        check();
      });

    afterEach(() => {
      vi.restoreAllMocks();
    });

    it('shows what others have done with the event and its members', async () => {
      await open('/events/rafting');
      await eventually(() => {
        expect(page().querySelector('app-event-members h2')?.textContent).toContain('46');
      });
      state().changeEvent('rafting', { name: 'Байдарки' });
      state().admit('rafting', 'Новичок');

      returnToTab();

      await eventually(() => {
        expect(heading()).toBe('Байдарки');
        expect(page().querySelector('app-event-members h2')?.textContent).toContain('47');
      });
    });

    it('does not touch an open form, even when the event is deleted', async () => {
      await open('/events/meeting');
      await click(button('Действия мероприятия'));
      await click(button('Редактировать'));
      const field = () => page().querySelector<HTMLInputElement>('app-event-form input');
      const input = field();
      if (input) {
        input.value = 'Общий сбор';
        input.dispatchEvent(new Event('input', { bubbles: true }));
      }
      state().events.update((all) => all.filter(({ id }) => id !== 'meeting'));
      const { requests } = TestBed.inject(SampleApi);
      requests.length = 0;

      returnToTab();

      await eventually(() => {
        expect(requests).toContain('/api/events/meeting');
      });
      await harness.fixture.whenStable();
      expect(field()).toBe(input);
      expect(field()?.value).toBe('Общий сбор');
    });

    it('tells that the shown event is gone and does not replace it with another one', async () => {
      await open('/');
      expect(heading()).toBe('Лесной лагерь');
      state().events.update((all) => all.filter(({ id }) => id !== 'forest-camp'));

      returnToTab();

      await eventually(() => {
        expect(page().textContent).toContain('Мероприятие недоступно');
      });
      expect(address()).toBe('/events/forest-camp');
    });

    it('finds an event when there was none', async () => {
      const all = state().events();
      state().events.set([]);
      await open('/');
      expect(page().textContent).toContain('Ближайших мероприятий нет');
      state().events.set(all);

      returnToTab();

      await eventually(() => {
        expect(heading()).toBe('Лесной лагерь');
      });
    });
  });

  it('keeps the page when another event is selected', async () => {
    await open('/');
    const workspace = page().querySelector('app-workspace-page');

    await goTo('/events/winter-hike');

    expect(heading()).toBe('Зимний поход');
    expect(page().querySelector('app-workspace-page')).toBe(workspace);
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

    await goTo('/events/winter-hike');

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
});
