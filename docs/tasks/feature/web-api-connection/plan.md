# Plan

Issue: #68. The pages get their data from the API instead of the sample data. The behaviour is described in
[SCREENS](../../../ru/requirements/SCREENS.md) ("Общее поведение" too), the contract in
[API conventions](../../../ru/api/conventions.md).

The task is done in several sessions on the branch `feature/web-api-connection`, with one pull request at the end.
**To continue:** take the first stage that is not done. Each stage ends with a review of the own changes, tests, a
commit and its status here. Between the stages 2 and 5 the pages are partly on the sample data, for example real events
without members: this is expected.

## Significant decisions

- **Services and DI.** Only the pages, the guards and the profile use the services (`Session`, `Events`,
  `EventCalendar`, `EventFinder`, `EventMembers`); the components in `ui/` keep their inputs and outputs. The services
  keep their public methods where possible. No interfaces and no `InjectionToken`: there is one implementation, and a
  test can replace a class through DI.
- **The types of the API stay in `data-access`** (`core/auth` for the session): there they become the types of `domain`.
- **State** is services with signals, without NgRx SignalStore (ADR-015 is updated).
- **After an action** the page waits for the answer and reads the data again; the button is busy meanwhile. There are no
  optimistic updates: the server decides about the rights and the statuses. The event is read again after a refusal too,
  and without an answer the button waits for the connection: only the event itself tells whether the action is done. A
  form that is not saved is the exception: it stays as it is and can be sent again.
- **Errors.** A refusal of the server is shown next to the action, its text is chosen by `code`. `vyat-notice` is only
  for problems with the connection: when an update in the background fails, the old data stays and one message is shown
  until the connection is back.
- **No answer** is an error without a `code`: no network, or a proxy instead of the API. While the connection is lost, it
  is checked every 5 seconds, on returning to the tab and by the button in the notice; the first opening of the site
  waits for it. An action shows only the notice then: `refusalText` in `core/api-errors.ts` gives `null`.
- **The session has ended** (`401` with `Common.Unauthorized`): at once to the sign-in with `returnUrl`, without the
  question about unsaved changes. An open form is lost (BACKLOG).
- **The address names the shown event:** `/` opens the nearest one and becomes `/events/<id>` without another step of the
  history, because the nearest event of another user is another one. An open form is not interrupted by this.
- **Two people edit one event:** the last one to save wins, as now (BACKLOG).
- **Data for development:** a CLI command `seed` of the host, only in Development, next to `invite-code` and
  `reset-password`: several users and events in different statuses. Needed because the sample data goes away.
- The built-in role is `Organizer` on the server and "Организатор" on the screen. The form of a role compares a new name
  with the names on the screen, so both languages are to be refused there.

## 1. Foundation and session

- **Status:** Done
- **What:** `Session` on the API: the current user is read before the first guard runs; sign-in, registration,
  nickname, password change, sign-out. The CSRF token on the start and after `401`. An interceptor for `401`, the
  mapping of error codes to texts, the notice about the connection, also when the site opens without it. `403` with
  `Identity.Nickname.NotGiven` leads to the page with the name. `User` gets the `id`: the members need it to find the
  user among them.

## 2. Reading events, `seed`

- **Status:** Done
- **What:** The command `seed`. The timeline by whole calendar years (`from`, `to`, every page of the list), the
  neighbours of an empty range (two lists with one item), the nearest event (`involvement=member` from now on), the
  selected event with its loading. A deleted or closed event opens the workspace with a message in its place.

## 3. Actions and the form

- **Status:** Done
- **What:** Create, edit, publish, open and close the registration, apply, withdraw, leave, cancel, delete. The dates
  go as the local time with the time zone. Errors of the fields in the form, the others under the button. After an
  action the timeline is up to date too.

## 4. Search

- **Status:** Done
- **What:** The list with loading by pages and the filters; an answer that is late does not replace a newer one. The ids
  for the timeline come from the same query for the years that it shows, not from the loaded pages of the list; the
  dates are compared on the page. After an action the list and the marks are read again. `PagedList` is ready for the
  stages 5 and 6, `SampleList` stands for it in the members until then.

## 5. Members, applications, roles

- **Status:** Done
- **What:** The lists by pages, the candidates (`GET /api/events/{id}/candidates`), adding, removing, assigning roles,
  decisions, own roles. The people are read after the event and again with it: its rights tell which lists the user may
  see, and any action may change the rights. A card may disappear before its action ends, for example when the user
  gives up their own rights.

## 6. Updating

- **Status:** Done
- **What:** Once a minute and on returning to the tab: the user, the selected event, its people, the timeline, an open
  search. A hidden tab asks for nothing. The open form, the scroll and the loaded length of the lists stay. The next
  update does not start before the previous one ends. The timeline reads only the shown years again, the others when the
  user returns to them; a closed search is read when it opens. An older answer does not undo an action of the user. An
  event that is not available any more stays while its form is open.

## 7. Finishing

- **Status:** Done
- **What:** The application has no sample data any more: what is left of it is the server of the tests in
  `data-access/testing/`. Every page is checked in the browser with the real backend, on a desktop and a phone. Review
  of the whole branch, documentation, pull request with `Closes #68`.
