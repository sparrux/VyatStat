# Стратегия тестирования

## Когда пишутся тесты

Тесты пишутся после того, как задача полностью выполнена, проверена и утверждена, или в момент, о котором договорились отдельно (например, после определённого пункта плана). Подробно — в [процессе разработки](workflow.md).

## Уровни тестов

| Уровень | Проект | Что проверяет | Инструменты |
|---|---|---|---|
| Unit | `UnitTests` | Доменные правила и инварианты, валидаторы, обработчики, которые не обращаются к БД | xUnit v3, Shouldly, `FakeTimeProvider` |
| Integration | `IntegrationTests` | Работу с БД: маппинг EF Core, миграции, фильтры запросов, частичные индексы | xUnit v3, Testcontainers (PostgreSQL) |
| Architecture | `ArchitectureTests` | Границы модулей и слоёв (см. [структуру репозитория](repository-structure.md)) | ArchUnitNET |
| Functional | `FunctionalTests` | Сценарии через HTTP API: аутентификация, коды ответов, ProblemDetails | xUnit v3, `WebApplicationFactory`, Testcontainers |
| Frontend unit | рядом с кодом (`*.spec.ts`) | Доменную логику фич, сторы, компоненты | Vitest |
| UI-компоненты | рядом с кодом (`*.stories.ts`) | Состояния и поведение компонентов, доступность (axe) — в каждой теме | Storybook, Vitest в Chromium |
| E2E | `tests/frontend/e2e` | Ключевые пользовательские сценарии целиком | Playwright |

Обработчики, которые работают с `I<Module>DbContext`, проверяются через HTTP API в `FunctionalTests`, а то, чего через API не видно (конфликт сохранения, фильтры), — в `IntegrationTests`. Фейков `DbContext` и провайдера EF Core InMemory нет: они ведут себя не как PostgreSQL (ADR-027).

Время в тестах управляется через `FakeTimeProvider`, а не через реальные часы (ADR-009).

Integration-тесты запускают один контейнер PostgreSQL 18 на весь прогон (assembly fixture), поэтому нужен работающий Docker. Каждый тест поднимает хост так же, как модуль (`AddHandlers`, `AddModuleDbContext`), и старт хоста применяет миграции. Данные тестов разделяются идентификаторами, а не очисткой БД. С colima Testcontainers нужен путь к сокету:

```bash
export DOCKER_HOST=unix://$HOME/.colima/default/docker.sock TESTCONTAINERS_DOCKER_SOCKET_OVERRIDE=/var/run/docker.sock
```

Architecture-тесты проверяют правила [структуры репозитория](repository-structure.md) двумя способами. Файлы `.csproj` из `src/backend`: имена папки, проекта и сборки, `RootNamespace` и разрешённые `ProjectReference` (компилятор выбрасывает ссылку, которой не пользуется код, поэтому по типам её не видно). Типы через ArchUnitNET: слои Kernel и модулей, доступ к другим модулям только через `*.Contracts`, ASP.NET Core только в слое `Api` (в `Infrastructure` — только `Microsoft.AspNetCore.Identity` и `Microsoft.AspNetCore.DataProtection`, ADR-024), EF Core не в `Domain` и `Contracts`. Тестовый проект ссылается на хост `Api`, а хост — на все модули, поэтому новый модуль проверяется без правок в тестах; если сборки проекта нет в выводе тестов, тест падает. Пространство имён по папке проверяет анализатор (IDE0130).

Functional-тесты поднимают настоящий хост из `Program.cs` через `WebApplicationFactory<Program>` в окружениях Development и Production. Как и в Integration-тестах, на весь прогон запускается один контейнер PostgreSQL 18; каждый хост получает в нём свою базу и при старте применяет к ней миграции. Клиент работает по HTTPS и хранит cookie, как браузер; изменяющие запросы сначала получают CSRF-токен через `GET /api/auth/antiforgery` (ADR-021). Отдельный тест проверяет, что у модели каждого модуля нет изменений без миграции.

## Именование тестов C#

Стиль **Given_When_Then** без служебных слов: три части через подчёркивание — условие, действие, ожидаемый результат.

```
<Условие>_<Действие>_<Результат>
```

Примеры:

```csharp
[Fact]
public void PublishedEvent_OpeningRegistration_RegistrationIsOpen() { }

[Fact]
public void DraftEvent_OpeningRegistration_ReturnsEventNotPublishedError() { }

[Fact]
public void StartTimeInPast_Publishing_ReturnsStartTimeInPastError() { }
```

- Части пишутся по-английски в PascalCase и разделяются подчёркиванием. Слова `Given`, `When`, `Then` в имени не пишутся.
- Тестовый класс называется по проверяемому объекту или сценарию: `EventPublishingTests`, `RegistrationTests`.
- Тело теста делится на блоки `// Given`, `// When`, `// Then`.

## Именование тестов TypeScript

`describe` называет проверяемый объект, `it` — поведение обычной английской фразой в настоящем времени, без `should`:

```ts
describe('EventStatus', () => {
  it('opens registration for a published event', () => {
    // Given
    // When
    // Then
  });
});
```

- Комментарии `// Given`, `// When`, `// Then` ставятся, если тест длиннее нескольких строк.
- Правила границ слоёв проверяет отдельный тест `src/frontend/eslint/boundaries.test.mjs`: он запускает ESLint на временном проекте и сверяет разрешённые и запрещённые импорты.
