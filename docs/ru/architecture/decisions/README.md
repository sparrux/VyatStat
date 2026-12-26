# Architecture Decision Records

Формат записи: контекст → решение → последствия. Статусы: Принято, Предложено, Заменено.

Один файл на решение: `ADR-NNN-<краткое-название>.md`.

| № | Решение | Статус |
|---|---|---|
| 001 | [Модульный монолит](ADR-001-modular-monolith.md) | Принято |
| 002 | [Идентификаторы UUID v7](ADR-002-uuid-v7.md) | Принято |
| 003 | [Registration — часть агрегата Event](ADR-003-registration-in-event-aggregate.md) | Принято |
| 004 | [Права роли — Value Object с boolean-флагами](ADR-004-role-permissions-value-object.md) | Принято |
| 005 | [Бэкенд на .NET 10 и ASP.NET Core](ADR-005-dotnet-10.md) | Принято |
| 006 | [Хостинг: один VPS с Docker Compose, репозиторий на GitHub](ADR-006-hosting-vps-docker-compose.md) | Принято |
| 007 | [Веб-клиент на Angular](ADR-007-angular-web-client.md) | Принято |
| 008 | [Монорепозиторий для бэкенда и веб-клиента](ADR-008-monorepo.md) | Принято |
| 009 | [Переходы статусов мероприятия по времени](ADR-009-time-based-event-transitions.md) | Принято |
| 010 | [Собственная реализация CQRS с pipeline](ADR-010-custom-cqrs-pipeline.md) | Принято |
| 011 | [Обработка ошибок через ErrorOr](ADR-011-error-handling-erroror.md) | Принято |
| 012 | [Minimal API как тонкая обёртка над CQRS](ADR-012-minimal-api.md) | Принято |
| 013 | [Наблюдаемость через .NET Aspire ServiceDefaults](ADR-013-observability-aspire.md) | Принято |
| 014 | [Собственная UI-библиотека и feature-архитектура фронтенда](ADR-014-custom-ui-library.md) | Принято |
| 015 | [Состояние на фронтенде: сервисы на signals](ADR-015-ngrx-signalstore.md) | Принято |
| 016 | [Локализация (i18n): русский, затем английский](ADR-016-i18n.md) | Принято, реализация отложена |
| 017 | [Структура репозитория](ADR-017-repository-structure.md) | Принято |
| 018 | [Мягкое удаление](ADR-018-soft-delete.md) | Принято |
| 019 | [Дата, время и часовой пояс мероприятия](ADR-019-event-time-zones.md) | Принято |
| 020 | [Темы оформления](ADR-020-themes.md) | Принято |
| 021 | [Аутентификация по cookie и защита от CSRF](ADR-021-cookie-auth-csrf.md) | Принято |
| 022 | [Рассылка доменных событий до сохранения](ADR-022-domain-events-before-save.md) | Принято |
| 023 | [Миграции БД при запуске приложения](ADR-023-migrations-at-startup.md) | Принято |
| 024 | [Пользователь модуля Identity — `IdentityUser` в Infrastructure](ADR-024-identity-user.md) | Принято |
| 025 | [Права члена мероприятия проверяет агрегат Event](ADR-025-permissions-in-event-aggregate.md) | Принято |
| 026 | [Одновременные изменения мероприятия: оптимистическая блокировка](ADR-026-optimistic-concurrency.md) | Принято |
| 027 | [Обработчики работают с интерфейсом DbContext модуля](ADR-027-module-dbcontext-interfaces.md) | Принято |
| 028 | [API-клиент фронтенда генерирует Orval](ADR-028-api-client-orval.md) | Принято |
