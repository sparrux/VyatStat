# Общие правила

- Все идентификаторы сущностей — **UUID v7** (`Guid`, генерируется через `Guid.CreateVersion7()`). UUID v7 упорядочен по времени, поэтому подходит для индексов БД (см. ADR-002).
- Модули не ссылаются на сущности друг друга напрямую, только по идентификатору (например, `UserId : Guid` в модуле Events — это Id пользователя из модуля Identity).
- Моменты времени хранятся в UTC (`DateTimeOffset` со смещением 0, в PostgreSQL — `timestamptz`). Часовой пояс мероприятия хранится отдельно (см. ADR-019).
- Перечисления хранятся в БД строкой — именем значения.
- Удаление мягкое: удаляемые сущности имеют поле `DeletedAt : DateTimeOffset?` и по умолчанию не попадают в запросы (см. ADR-018).

# Events

## Агрегат Event

**Event** — мероприятие. Корень агрегата. Внутри него находятся члены мероприятия, роли и заявки на регистрацию.

| Поле | Тип | Описание |
|---|---|---|
| Id | Guid (v7) | |
| Name | String | Название, 3–100 символов. Для поиска по части названия — триграммный индекс (`pg_trgm`) |
| Description | String | Описание, до 10 000 символов; пустая строка, если описания нет |
| Schedule | Schedule | Даты начала и завершения, часовой пояс |
| Status | EventStatus | Статус жизненного цикла |
| Privacy | EventPrivacy | Приватность |
| RegistrationStatus | EventRegistrationStatus | Состояние приёма заявок |
| RegistrationPolicy | EventRegistrationPolicy | Политика подтверждения заявок |
| Actors | IReadOnlyCollection\<EventActor\> | Члены мероприятия |
| Roles | IReadOnlyCollection\<EventRole\> | Роли мероприятия |
| Registrations | IReadOnlyCollection\<Registration\> | Заявки на участие |
| CreatedAt | DateTimeOffset | Дата создания |
| DeletedAt | DateTimeOffset? | Дата мягкого удаления |

Одновременные изменения мероприятия обнаруживаются по версии строки в БД, в доменной модели её нет (ADR-026).

**EventActor** — член мероприятия (пользователь, который стал участником). Сущность внутри Event.
- `Id : Guid`, `UserId : Guid`, `Roles : IReadOnlyCollection<EventActorRole>`, `JoinedAt : DateTimeOffset`, `DeletedAt : DateTimeOffset?`
- Инвариант: у члена мероприятия всегда есть хотя бы одна роль.
- Выйти из мероприятия можно в статусах `Draft`, `Published`, `Ongoing`; Создатель выйти не может.
- Выход из мероприятия и удаление члена — мягкое удаление записи. Если пользователь вернётся, создаётся новая запись EventActor.

**EventActorRole** — роль, присвоенная конкретному члену мероприятия (связь EventActor ↔ EventRole).

**EventRole** — роль в рамках мероприятия. Сущность внутри Event.
- `Id : Guid`, `Name : String`, `Kind : EventRoleKind`, `Permissions : EventPermissions`, `DeletedAt : DateTimeOffset?`
- `Name` встроенной роли совпадает с её `Kind`: текст для неё показывает фронтенд.
- Встроенные роли создаются вместе с мероприятием и не удаляются. Роль «Создатель» нельзя и изменить; у «Организатора» и «Участника» можно менять права.
- При удалении собственной роли члены, у которых она была единственной, получают роль «Участник».
- `Name` собственной роли — до 50 символов, без пробелов по краям, уникально среди действующих ролей мероприятия без учёта регистра.

**EventPermissions** — Value Object внутри EventRole: набор boolean-флагов, по одному на каждое возможное право управления мероприятием. Заменяет отдельную сущность RolePermission (см. ADR-004).

| Флаг | Право |
|---|---|
| CanEditInfo | Изменение информации мероприятия (название, описание, расписание, приватность, политика подтверждения заявок) |
| CanPublish | Публикация мероприятия |
| CanCancel | Отмена мероприятия |
| CanChangeRegistrationStatus | Открытие и закрытие регистрации |
| CanManageRegistrations | Подтверждение и отклонение заявок |
| CanAddActors | Добавление пользователей в мероприятие напрямую, без заявки |
| CanRemoveActors | Удаление членов мероприятия |
| CanAssignRoles | Назначение и снятие ролей у членов мероприятия |
| CanManageRoles | Создание, удаление ролей и изменение их прав |

*Список флагов предварительный. Удаление мероприятия — не флаг: удалить мероприятие может только Создатель.*

**Registration** — заявка пользователя на участие в мероприятии. Сущность внутри Event (не отдельный агрегат, см. ADR-003).
- `Id : Guid`, `UserId : Guid`, `Status : RegistrationStatus`, `CreatedAt : DateTimeOffset`, `ResolvedAt : DateTimeOffset?`, `RejectionReason : RejectionReason?`
- Меняют заявку методы `Event`: `SubmitRegistration`, `CancelRegistration`, `ApproveRegistration`, `RejectRegistration`. Решение по заявке принимается один раз.
- У одного пользователя в мероприятии может быть несколько заявок (история), но не больше одной в статусе `Pending`.

**RejectionReason** — `ByOrganizer` (отклонил организатор), `EventStarted` (мероприятие началось), `EventCancelled` (мероприятие отменено). Нужен, чтобы пользователю было понятно, почему отклонена заявка.

**Методы Event, связанные со временем** (см. ADR-009): `Start(now)` и `Complete(now)` ничего не делают, если их время не пришло; `ApplyTimeTransitions(now)` применяет оба. `Start(now)` переводит в `Ongoing`, закрывает регистрацию и отклоняет заявки в `Pending`; `Complete(now)` переводит в `Completed`; `Cancel(userId, now)` переводит в `Cancelled` из `Published` или `Ongoing`, закрывает регистрацию и отклоняет заявки в `Pending`.

**Методы, которые вызывает пользователь,** принимают его `userId`: агрегат сам проверяет права (ADR-025).

**Методы регистрации:** `OpenRegistration(userId, now)` — только в статусе `Published` и при `StartsAt > now`; `CloseRegistration(userId, now)` — прекращает приём новых заявок, заявки в `Pending` остаются. Повторный вызов обоих ничего не меняет.

**Методы состава:** `AddActor(newUserId, userId, now)` — добавляет участника без заявки, а его заявку в `Pending` одобряет; `RemoveActor(actorId, userId, now)` — удаляет любого члена, кроме Создателя; `Leave(userId, now)` — выход. В статусах `Completed` и `Cancelled` состав не меняется. Существование добавляемого пользователя проверяет обработчик команды через `IUserDirectory`.

**Методы ролей:** `CreateRole(name, permissions, userId, now)`, `EditRole(roleId, name, permissions, userId, now)` и `DeleteRole(roleId, userId, now)` требуют `CanManageRoles`; `AssignRoles(actorId, roleIds, userId, now)` заменяет все роли члена и требует `CanAssignRoles`. Все четыре меняют только те права, которые есть у самого пользователя, иначе возвращают `BeyondOwnPermissions`. В статусах `Completed` и `Cancelled` роли не меняются.

## Value Objects и перечисления

**EventRoleKind** — `Creator`, `Organizer`, `Participant` (встроенные), `Custom` (созданные членами мероприятия).

**Schedule** — `StartsAt : DateTimeOffset` (UTC), `EndsAt : DateTimeOffset` (UTC), `TimeZoneId : String` (IANA, например `Europe/Moscow`). Инварианты: `StartsAt < EndsAt`, `TimeZoneId` — существующий часовой пояс. Создаётся из локальных даты и времени и часового пояса (см. ADR-019).

Правила публикации и переноса: опубликовать можно при `StartsAt > now`; в статусе `Published` новое `StartsAt` тоже должно быть больше `now`.

**EventStatus** — статус жизненного цикла мероприятия:

| Значение | Название | Описание |
|---|---|---|
| Draft | Черновик | Мероприятие создано, его видят только члены мероприятия |
| Published | Опубликовано | Мероприятие опубликовано, до его начала |
| Ongoing | Проводится | Опубликовано, и `StartsAt <= Сейчас < EndsAt` |
| Completed | Завершено | Опубликовано, и `Сейчас >= EndsAt` |
| Cancelled | Отменено | Мероприятие отменено уполномоченным членом |

**EventPrivacy**:
- `Public` (Публичное) — мероприятие доступно всем пользователям.
- `Private` (Закрытое) — мероприятие доступно только его членам и пользователям, чья заявка на участие в статусе `Pending` (они подали её, пока мероприятие было публичным).

**EventRegistrationStatus** — `Closed` (по умолчанию), `Open`.

**EventRegistrationPolicy** — `Manual` (заявку подтверждает уполномоченный член), `Auto` (заявка подтверждается сразу). Новая политика действует только на новые заявки.

**RegistrationStatus** — `Pending`, `Approved`, `Rejected`, `Cancelled`.

# Identity

**User** — пользователь проекта. Не доменный агрегат, а `IdentityUser<Guid>` в `Identity.Infrastructure` (ADR-024): правила данных проверяют валидаторы команд, ограничения — константы `UserConstraints` в `Identity.Domain`.

| Поле | Тип | Описание |
|---|---|---|
| Id | Guid (v7) | |
| Login | String | `UserName` в Identity. Уникальный без учёта регистра, 6–64 символа (латиница, цифры, `_ . -`), используется для входа |
| PasswordHash | String | Хэш пароля (пароль: 6–64 символа, ≥1 заглавная, ≥1 цифра, ≥1 спецсимвол) |
| Nickname | String | Отображаемое имя, 2–24 символа, не уникален; буквы (рус./лат.), цифры, пробел, `_ . -` |
| Email | String? | Необязательный, указывается при регистрации; не уникален и не подтверждается |

Блокировка после 5 неудачных попыток входа на 30 минут, сессии и смена пароля реализуются средствами ASP.NET Core Identity (счётчик попыток, `LockoutEnd`, `SecurityStamp`) и в доменную модель не выносятся.

Глобальные роли пользователя появятся позже (см. [BACKLOG](../product/BACKLOG.md)).

**RegistrationInvite** — код доступа к регистрации на сайте, агрегат. Один действующий код на проект; генерируется CLI-командой, при повторной генерации старый код перестаёт действовать.
- `Code : String` — 32 криптостойких случайных байта в base64url (43 символа). Хранится открыто, чтобы CLI мог показать текущий код снова; утечка БД даёт только возможность зарегистрироваться.
- `CreatedAt : DateTimeOffset`

# Storage

*Описывается в рамках версии 0.2.0.*
