# Стратегия тестирования

## Когда пишутся тесты

Тесты пишутся после того, как задача полностью выполнена, проверена и утверждена, или в момент, о котором договорились отдельно (например, после определённого пункта плана). Подробно — в [процессе разработки](workflow.md).

## Уровни тестов

| Уровень | Проект | Что проверяет | Инструменты |
|---|---|---|---|
| Unit | `UnitTests` | Доменные правила и инварианты, обработчики команд без инфраструктуры | xUnit v3, Shouldly, `FakeTimeProvider` |
| Integration | `IntegrationTests` | Работу с БД: маппинг EF Core, миграции, фильтры запросов, частичные индексы | xUnit v3, Testcontainers (PostgreSQL) |
| Architecture | `ArchitectureTests` | Границы модулей и слоёв (см. [структуру репозитория](repository-structure.md)) | ArchUnitNET |
| Functional | `FunctionalTests` | Сценарии через HTTP API: аутентификация, коды ответов, ProblemDetails | xUnit v3, `WebApplicationFactory`, Testcontainers |
| Frontend unit | рядом с кодом (`*.spec.ts`) | Доменную логику фич, сторы, компоненты | Vitest |
| UI-компоненты | `@vyat/ui` | Состояния компонентов и доступность | Storybook |
| E2E | `tests/frontend/e2e` | Ключевые пользовательские сценарии целиком | Playwright |

Время в тестах управляется через `FakeTimeProvider`, а не через реальные часы (ADR-009).

Integration-тесты запускают один контейнер PostgreSQL 18 на весь прогон (assembly fixture), поэтому нужен работающий Docker. Каждый тест поднимает хост так же, как модуль (`AddHandlers`, `AddModuleDbContext`), и старт хоста применяет миграции. Данные тестов разделяются идентификаторами, а не очисткой БД. С colima Testcontainers нужен путь к сокету:

```bash
export DOCKER_HOST=unix://$HOME/.colima/default/docker.sock TESTCONTAINERS_DOCKER_SOCKET_OVERRIDE=/var/run/docker.sock
```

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

Определим при настройке фронтенда.
