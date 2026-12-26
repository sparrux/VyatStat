# ADR-024. Пользователь модуля Identity — `IdentityUser` в Infrastructure

**Статус:** Принято (2026-12-20)

**Обновление (2026-12-21).** Сессии и ключи Data Protection: пункты 3 и 4.

**Обновление (2026-12-26).** Никнейм вводится после регистрации: пункт 1.

**Контекст.** Логин, хэш пароля, блокировку после неудачных попыток и завершение сессий даёт ASP.NET Core Identity ([ADR-021](ADR-021-cookie-auth-csrf.md)). Его типы (`IdentityUser`, `UserManager`) лежат в пространстве имён `Microsoft.AspNetCore.Identity`, хотя к HTTP отношения не имеют. Правила архитектуры запрещают `Microsoft.AspNetCore` вне слоя `Api`. Другим модулям от пользователя нужен только `UserId` ([модель данных](../data-models.md)).

**Варианты.**
- *Доменный агрегат `User` и своё хранилище Identity.* Домен чистый, одна таблица, но нужно реализовать `IUserStore` с паролем, блокировкой и security stamp поверх теневых свойств EF.
- *Доменный агрегат `User` и отдельная учётная запись `IdentityUser` с тем же Id.* Стандартное хранилище EF, но две таблицы и логин в двух местах.
- *Только `IdentityUser`.* Пользователь — класс `User : IdentityUser<Guid>` в `Identity.Infrastructure` со стандартным хранилищем EF. Доменного агрегата нет, правила данных — в валидаторах команд.

**Решение.** Только `IdentityUser`.
1. **Пользователь.** `User : IdentityUser<Guid>` в `Identity.Infrastructure`: логин — `UserName`, никнейм — своё свойство `Nickname` (`null`, пока пользователь не введёт его после регистрации), email необязательный. Id — UUID v7 ([ADR-002](ADR-002-uuid-v7.md)) из конструктора.
2. **Хранение.** `IdentityModuleDbContext` наследует `IdentityUserContext<User, Guid>` (пользователи без ролей Identity), схема `identity`. Он не может наследовать `ModuleDbContext`, поэтому сам задаёт схему и вызывает `ApplyKernelConventions()`. Таблицы, индексы и внешние ключи переименованы в snake_case. Версия схемы Identity — 2: таблицы passkeys в 0.1.0 не нужны.
3. **Слои.** `Identity.Application` работает с пользователями через свой интерфейс (`IUserAccounts`), который реализует `Identity.Infrastructure` через `UserManager`, а с сессиями — через `IUserSessions` (`SignInManager`). Cookie сессии настраивает `Identity.Api` (`AddIdentityApi()`). Правила логина, пароля и никнейма проверяет валидатор команды с кодами ошибок модуля; проверки пароля Identity выключены, чтобы правило было в одном месте. Ограничения — константы в `Identity.Domain` (`UserConstraints`).
4. **Исключение в правилах архитектуры.** Слой `Infrastructure` может зависеть от `Microsoft.AspNetCore.Identity` и ниже и от `Microsoft.AspNetCore.DataProtection` (ключи хранятся в схеме модуля, [ADR-021](ADR-021-cookie-auth-csrf.md)), остальной `Microsoft.AspNetCore` ему по-прежнему запрещён. Для `Domain`, `Application` и `Contracts` запрет полный.

**Последствия.**
- Меньше всего своего кода: вход, блокировка и смена пароля (#16, #17) — штатные `UserManager` и `SignInManager`.
- В Identity нет доменного агрегата пользователя. Если у пользователя появятся свои доменные правила (глобальные роли из [BACKLOG](../../product/BACKLOG.md)), решение пересматривается.
- Остаются неиспользуемые колонки и таблицы Identity (телефон, внешние логины, токены). Внешние логины понадобятся вместе с внешними провайдерами.
