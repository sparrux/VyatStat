# Стратегия тестирования

## Когда пишутся тесты

Тесты пишутся после того, как задача полностью выполнена, проверена и утверждена, или в момент, о котором договорились отдельно (например, после определённого пункта плана). Подробно — в [процессе разработки](workflow.md).

## Уровни тестов

| Уровень | Проект | Что проверяет | Инструменты |
|---|---|---|---|
| Unit | `VyatStat.UnitTests` | Доменные правила и инварианты, обработчики команд без инфраструктуры | xUnit v3, Shouldly, `FakeTimeProvider` |
| Integration | `VyatStat.IntegrationTests` | Работу с БД: маппинг EF Core, миграции, фильтры запросов, частичные индексы | xUnit v3, Testcontainers (PostgreSQL) |
| Architecture | `VyatStat.ArchitectureTests` | Границы модулей и слоёв (см. [структуру репозитория](repository-structure.md)) | ArchUnitNET |
| Functional | `VyatStat.FunctionalTests` | Сценарии через HTTP API: аутентификация, коды ответов, ProblemDetails | xUnit v3, `WebApplicationFactory`, Testcontainers |
| Frontend unit | рядом с кодом (`*.spec.ts`) | Доменную логику фич, сторы, компоненты | Vitest |
| UI-компоненты | `@vyat/ui` | Состояния компонентов и доступность | Storybook |
| E2E | `tests/frontend/e2e` | Ключевые пользовательские сценарии целиком | Playwright |

Время в тестах управляется через `FakeTimeProvider`, а не через реальные часы (ADR-009).

## Именование тестов C#

Стиль **Given_When_Then**: условие, действие, ожидаемый результат.

```
Given<Условие>_When<Действие>_Then<Результат>
```

Примеры:

```csharp
[Fact]
public void GivenPublishedEvent_WhenOpeningRegistration_ThenRegistrationIsOpen() { }

[Fact]
public void GivenDraftEvent_WhenOpeningRegistration_ThenReturnsEventNotPublishedError() { }

[Fact]
public void GivenStartTimeInPast_WhenPublishing_ThenReturnsStartTimeInPastError() { }
```

- Части пишутся по-английски в PascalCase и разделяются подчёркиванием.
- Тестовый класс называется по проверяемому объекту или сценарию: `EventPublishingTests`, `RegistrationTests`.
- Тело теста делится на блоки `// Given`, `// When`, `// Then`.

## Именование тестов TypeScript

Определим при настройке фронтенда.
