# Software Architecture Document (обзор архитектуры)

Решения, на которые ссылается документ, — в [decisions](decisions/README.md).

## Glossary

- **Модуль** — независимая часть модульного монолита со своей доменной моделью и схемой БД (см. [модули](modules.md)).
- **Фича (feature)** — вертикальный срез фронтенда, соответствующий бизнес-области (мероприятия, пользователи и т.д.).

## Общая схема

```
Браузер ── HTTPS ──► Caddy (reverse proxy, TLS)
                       ├──► Angular (статика)
                       └──► ASP.NET Core API (модульный монолит)
                               ├── Module.Events
                               ├── Module.Identity
                               └── Module.Storage (0.2.0)
                                     │
                                PostgreSQL (схема на модуль)
                               OTLP ──► grafana/otel-lgtm
```

## Технологический стек

Статус «Принято» — решение зафиксировано, «Предложено» — ждёт подтверждения.

### Бэкенд

| Область | Решение | Статус |
|---|---|---|
| Платформа | .NET 10 (LTS), ASP.NET Core — ADR-005 | Принято |
| Архитектура | Модульный монолит, DDD — ADR-001 | Принято |
| API | Minimal API, тонкая обёртка над CQRS — ADR-012 | Принято |
| CQRS | Собственная реализация с pipeline (логирование, валидация) — ADR-010 | Принято |
| Ошибки | ErrorOr, преобразование в ProblemDetails — ADR-011 | Принято |
| Валидация | FluentValidation (шаг pipeline) | Принято |
| БД | PostgreSQL 18, схема на модуль | Принято |
| ORM | EF Core 10 + Npgsql, миграции на модуль | Принято |
| Идентификаторы | UUID v7 — ADR-002 | Принято |
| Аутентификация | ASP.NET Core Identity + HttpOnly cookie, antiforgery — ADR-021 | Принято |
| Время | `TimeProvider` — ADR-009 | Принято |
| Фоновые задачи | `BackgroundService` — ADR-009 | Принято |
| OpenAPI | Microsoft.AspNetCore.OpenApi + Scalar | Принято |
| Наблюдаемость | .NET Aspire ServiceDefaults, OpenTelemetry → grafana/otel-lgtm — ADR-013 | Принято |
| Локальный запуск | .NET Aspire AppHost | Принято |
| Тесты | xUnit v3, Testcontainers (PostgreSQL), Shouldly, ArchUnitNET | Принято |

### Фронтенд

| Область | Решение | Статус |
|---|---|---|
| Фреймворк | Angular (актуальная версия), TypeScript — ADR-007 | Принято |
| UI-библиотека | Собственная, на базе Angular CDK — ADR-014 | Принято |
| Архитектура | Feature-based + DDD-слои внутри фичи — ADR-014 | Принято |
| Компоненты | Standalone, signals, zoneless, новый control flow (`@if`, `@for`) | Принято |
| Состояние | NgRx SignalStore на фичу, `httpResource` для простых чтений — ADR-015 | Принято |
| Локализация | Отложена: в 0.1.0 только русский. Позже Transloco (ru, en), JSON по фичам; бэкенд уже отдаёт коды ошибок — ADR-016 | Принято |
| Темы | Наборы дизайн-токенов, светлая и тёмная, по умолчанию как в системе, выбор хранится локально — ADR-020 | Принято |
| Стили | SCSS + дизайн-токены в CSS custom properties, Mobile First | Принято |
| Навигация | Нет в 0.1.0: страницы входа и рабочее пространство, см. [SCREENS](../requirements/SCREENS.md) | Отложено |
| API-клиент | Генерация из OpenAPI, Orval — ADR-028 | Принято |
| UI Tester | Storybook для UI-библиотеки | Принято |
| Тесты | Vitest (unit), Playwright (e2e) | Принято |
| Качество кода | ESLint (angular-eslint), Stylelint, Prettier, проверка границ слоёв | Принято |
| Пакетный менеджер | pnpm | Принято |

### Инфраструктура

| Область | Решение | Статус |
|---|---|---|
| Хостинг | Один VPS, Docker Compose — ADR-006 | Принято |
| Reverse proxy | Caddy (автоматический HTTPS) | Принято |
| Репозиторий | GitHub, монорепо — ADR-008 | Принято |
| CI/CD | GitHub Actions → образы в GHCR → деплой по SSH | Принято |
| Резервные копии | Ежедневный `pg_dump` с копией вне сервера | Принято |

## Структура фронтенда

Angular workspace из двух проектов: приложение и собственная UI-библиотека. Расположение в репозитории — см. [структуру репозитория](../development/repository-structure.md).

```
src/frontend/
├── projects/
│   ├── ui/src/                  # собственная UI-библиотека (@vyat/ui), всё публичное — в public-api.ts
│   │   ├── tokens/              # дизайн-токены: цвета, тени, шрифт, отступы, радиусы; темы и их реестр
│   │   ├── primitives/          # основные элементы: кнопки, поля ввода, списки, иконки, метки
│   │   ├── cards/               # карточка, строка списка, пустое состояние, заглушка загрузки
│   │   ├── components/          # составные: вкладки, всплывающая карточка, бутон, вопрос, промежуток дат (на Angular CDK)
│   │   ├── stories/             # истории Storybook без компонента: токены; остальные лежат рядом с компонентами
│   │   ├── styles/              # общие SCSS-миксины: рельеф кнопки, поля, всплывающего
│   │   ├── utils/               # общие типы и функции библиотеки
│   │   └── styles.scss          # глобальные стили: шрифт, токены, основа страницы
│   └── app/
│       ├── src/styles/          # SCSS-миксины приложения: ширина раскладки для ПК, вид форм, плавное появление
│       └── src/app/
│           ├── core/            # каркас приложения: auth, тема, HTTP-интерсепторы, layout, обработка ошибок
│           ├── shared/          # общие утилиты без бизнес-логики
│           ├── api/             # сгенерированный из OpenAPI клиент
│           └── features/
│               ├── events/
│               │   ├── domain/       # модели, правила, чистый TypeScript без Angular
│               │   ├── data-access/  # вызовы API, NgRx SignalStore, маппинг DTO → домен
│               │   ├── ui/           # презентационные компоненты (input/output, без сервисов)
│               │   ├── pages/        # страницы и контейнеры, маршруты фичи
│               │   ├── index.ts      # публичный API фичи, если она нужна другим
│               │   └── i18n/         # переводы фичи: ru.json, en.json (после 0.1.0, ADR-016)
│               └── identity/
│                   └── ...
```

Правила зависимостей (проверяются ESLint):
- `pages → ui, data-access, domain`; `data-access → domain, api`; `ui → domain, @vyat/ui`; `domain` ни от чего не зависит.
- `shared` доступен всем слоям, кроме `domain`; `core` — слоям `pages` и `data-access`. `core` использует `api`, `shared` и `@vyat/ui`. Корень приложения (маршруты) подключает `pages` фич, `core`, `shared` и `@vyat/ui`.
- `domain` не импортирует и npm-пакеты, в том числе Angular и RxJS.
- Фича не импортирует другую фичу напрямую. Общее выносится в `shared` или в публичный API фичи — `index.ts` в её корне; он доступен слоям `pages` и `data-access` других фич.
- `@vyat/ui` не знает о фичах и бизнес-логике. Приложение импортирует её только как `@vyat/ui`: это путь к исходникам в `tsconfig.json`, собирать библиотеку перед запуском не нужно.
- Фичи загружаются лениво (lazy routes).
