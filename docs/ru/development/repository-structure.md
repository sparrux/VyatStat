# Структура репозитория

Монорепозиторий: бэкенд, веб-клиент, тесты, инфраструктура и документация ([ADR-008](../architecture/decisions/ADR-008-monorepo.md)). Структура учитывает модульный монолит (ADR-001), .NET Aspire (ADR-013) и feature-архитектуру фронтенда (ADR-014).

```
VyatStat/
│
├── .github/
│   ├── workflows/
│   │   ├── ci.yml                 # общий пайплайн PR и push в develop: вызывает backend, api-client и frontend
│   │   ├── backend.yml            # форматирование, сборка и тесты .NET
│   │   ├── api-client.yml         # API-клиент соответствует эндпоинтам бэкенда
│   │   ├── frontend.yml           # форматирование, lint, сборка и тесты Angular
│   │   ├── code-quality.yml       # проверки безопасности (позже, см. BACKLOG)
│   │   └── release.yml            # образы в GHCR и деплой на VPS
│   ├── ISSUE_TEMPLATE/
│   └── PULL_REQUEST_TEMPLATE.md
│
├── .config/
│   └── dotnet-tools.json          # локальные .NET-инструменты (dotnet-ef и др.)
│
├── .claude/
│   └── skills/                    # навыки агента (версии в skills-lock.json)
│
├── docs/
│   ├── ru/                        # документация на русском (основная)
│   │   ├── product/               # PRD, ROADMAP, BACKLOG
│   │   ├── requirements/          # FRS, NFR, USE_CASES
│   │   ├── architecture/
│   │   │   ├── overview.md        # SAD: общая схема и стек
│   │   │   ├── system-context.md
│   │   │   ├── components.md
│   │   │   ├── data-flow.md
│   │   │   ├── modules.md
│   │   │   ├── data-models.md
│   │   │   └── decisions/         # ADR-NNN-<название>.md, один файл на решение
│   │   ├── development/           # getting-started, coding-standards, debugging, структура репозитория
│   │   ├── deployment/            # docker, environments
│   │   └── api/
│   ├── en/                        # английская версия (позже), та же структура
│   └── diagrams/                  # диаграммы (drawio), общие для всех языков
│
├── src/
│   ├── backend/
│   │   ├── AppHost/                       # Aspire: локальный запуск окружения
│   │   ├── ServiceDefaults/               # Aspire: OpenTelemetry, health checks
│   │   ├── Api/                           # хост: точка сборки модулей, Program.cs, CLI-команды
│   │   ├── Kernel/                        # общий фундамент, без бизнес-логики
│   │   │   ├── Kernel.Domain/             # AggregateRoot, Entity, доменные события, ISoftDeletable
│   │   │   ├── Kernel.Application/        # интерфейсы CQRS, pipeline, IUnitOfWork, страницы списков
│   │   │   ├── Kernel.Infrastructure/     # база для EF, фоновые задачи
│   │   │   └── Kernel.Api/                # ErrorOr → HTTP-ответы, фильтры, общие типы ответов (ADR-012)
│   │   └── Modules/
│   │       ├── Events/
│   │       │   ├── Events.Domain/
│   │       │   ├── Events.Application/
│   │       │   ├── Events.Infrastructure/ # EF, схема events, миграции
│   │       │   ├── Events.Api/            # Minimal API эндпоинты модуля
│   │       │   └── Events.Contracts/      # публичный контракт для других модулей
│   │       └── Identity/
│   │           └── ...                    # те же 5 проектов
│   │
│   └── frontend/                          # Angular workspace
│       ├── .storybook/                    # настройки Storybook
│       ├── projects/
│       │   ├── app/                       # приложение (структура — в architecture/overview.md)
│       │   └── ui/                        # собственная UI-библиотека @vyat/ui + Storybook
│       ├── eslint/                        # границы слоёв (boundaries.mjs) и тест на них
│       ├── checks/                        # тест тем: набор токенов, контраст, запрет сырых цветов
│       ├── angular.json
│       ├── eslint.config.mjs
│       ├── stylelint.config.mjs
│       ├── vitest.config.ts               # тесты правил и историй Storybook
│       ├── proxy.conf.mjs                 # dev-сервер: /api → API
│       ├── package.json
│       ├── tsconfig.json
│       └── README.md
│
├── tests/
│   ├── backend/
│   │   ├── UnitTests/                     # внутри — папки по модулям
│   │   ├── IntegrationTests/              # Testcontainers (PostgreSQL)
│   │   ├── ArchitectureTests/             # ArchUnitNET: границы модулей и слоёв
│   │   └── FunctionalTests/               # сценарии через HTTP API
│   └── frontend/
│       └── e2e/                           # Playwright
│
├── infrastructure/
│   ├── docker/
│   │   ├── backend.Dockerfile
│   │   └── frontend.Dockerfile
│   ├── compose/
│   │   ├── docker-compose.yml             # продакшен
│   │   └── docker-compose.dev.yml         # проверка продакшен-схемы на своей машине
│   ├── caddy/
│   │   └── Caddyfile                      # reverse proxy и HTTPS
│   └── scripts/                           # бэкапы БД, обслуживание сервера
│
├── tools/
│   ├── scripts/                           # служебные скрипты разработки
│   └── generators/
│       └── api-client/                    # контракт openapi.json и генерация API-клиента из него (ADR-028)
│
├── .editorconfig
├── .gitignore
├── .gitattributes
├── .dockerignore
├── global.json                    # версия .NET SDK (только в корне: SDK не ищет его в .config/)
├── Directory.Build.props          # общие настройки MSBuild для всех проектов
├── Directory.Packages.props       # центральное управление версиями NuGet-пакетов
├── BannedSymbols.txt              # запрещённые API: текущее время и Guid.NewGuid (RS0030)
├── VyatStat.slnx                  # решение в формате .slnx (по умолчанию в .NET 10)
├── skills-lock.json
├── README.md
├── CONTRIBUTING.md
├── SECURITY.md
├── LICENSE
└── CHANGELOG.md                   # изменения по версиям SemVer
```

## Структура модуля

Образец — модуль Identity. Новые модули повторяют её; папка создаётся, когда в ней появляется первый файл.

```
Identity/
├── Identity.Domain/
│   ├── Invites/                           # папка на агрегат или область: сущности, ограничения
│   └── Users/
├── Identity.Application/
│   ├── IdentityErrorCodes.cs              # все коды ошибок модуля в одном месте
│   ├── IIdentityDbContext.cs              # БД модуля для обработчиков (ADR-027)
│   └── Features/
│       └── Users/                         # папка на область
│           ├── UserErrors.cs              # ошибки ErrorOr области, коды — из IdentityErrorCodes
│           ├── Abstractions/              # интерфейсы, которые реализует Infrastructure
│           ├── Commands/
│           │   └── RegisterUser/          # команда, обработчик и валидатор
│           └── Queries/                   # запросы на чтение, так же по папке на запрос
├── Identity.Infrastructure/
│   ├── IdentityModule.cs                  # регистрация модуля в хосте
│   ├── Models/                            # модели хранения, которых нет в домене
│   ├── Persistence/                       # DbContext
│   │   ├── Configurations/                # IEntityTypeConfiguration<T>
│   │   └── Migrations/
│   └── Services/                          # реализации интерфейсов из Abstractions
└── Identity.Api/
    └── Endpoints/
        ├── IdentityEndpoints.cs           # MapIdentityEndpoints(): список эндпоинтов модуля
        └── Users/                         # папка на область
            ├── UsersEndpoint.cs           # эндпоинты области
            ├── Requests/                  # тела запросов от пользователя
            └── Responses/                 # ответы пользователю
```

- Если ошибки возвращает сам домен, `<Module>ErrorCodes.cs` лежит в корне `<Module>.Domain`, а `<Агрегат>Errors.cs` — рядом с агрегатом, как в модуле Events (ADR-025).
- Папка `Abstractions` внутри `Application` — внутренние интерфейсы модуля к тому, что скрывает `Infrastructure` (например, ASP.NET Core Identity). Для запросов к БД они не нужны: обработчики работают с `I<Module>DbContext` (ADR-027). Публичный контракт для других модулей — отдельный проект `<Module>.Contracts`.

## Правила

### Бэкенд
- Каждый модуль состоит из пяти проектов: `Domain`, `Application`, `Infrastructure`, `Api`, `Contracts`. `Contracts` создаётся, когда модуль впервые понадобится другому модулю.
- Зависимости внутри модуля: `Api → Application → Domain`; `Infrastructure → Application, Domain`; `Contracts` ни от чего не зависит, кроме Kernel.
- Модуль может ссылаться на другой модуль только через его `*.Contracts`, и только из `Application` и `Infrastructure`. Свой `Contracts` модуль реализует там же.
- Слой модуля ссылается на тот же или более низкий слой Kernel: `Domain` → `Kernel.Domain`, `Application` → `Kernel.Application`, `Infrastructure` → `Kernel.Infrastructure`, `Api` → `Kernel.Api`; `Contracts` → `Kernel.Application`, `Kernel.Domain`.
- Проекты бэкенда называются без префикса `VyatStat.`: хост и Aspire (`Api`, `AppHost`, `ServiceDefaults`), Kernel (`Kernel.Domain`, `Kernel.Api`), модули (`Events.Domain`, `Identity.Contracts`) и тесты (`UnitTests`, `ArchitectureTests`). Папка проекта, файл `.csproj` и имя сборки совпадают с именем проекта. Пространство имён — с префиксом: `VyatStat.Api`, `VyatStat.Kernel.Domain`, `VyatStat.Events.Domain` (задаётся через `RootNamespace`).
- Хост `Api` подключает модули и ссылается на их `Api` и `Infrastructure`, а также на Kernel и `ServiceDefaults`. На хост не ссылается ни один проект `src`.
- CLI-команды — часть хоста: `dotnet Api.dll <команда>` собирает хост как обычно, но веб-сервер не запускает; база уже должна быть мигрирована работающим API. Команды: `invite-code generate` (новый код приглашения), `invite-code show` (текущий код), `reset-password <логин>` (новый случайный пароль) и `seed` (вымышленные пользователи и мероприятия для разработки; работает только в Development и только один раз для базы, печатает логин и пароль; в Aspire — ресурс `seed` с ручным запуском). Результат — готовая ссылка на регистрацию или пароль — печатается в stdout, логи — в stderr; адрес сайта берётся из настройки `Site:Url`. Локально код генерирует ресурс `invite-code` в Aspire Dashboard (запуск вручную, ссылка — в его логе).
- `Kernel` не содержит бизнес-логики и не зависит от модулей.
- `Kernel.Api` — единственный проект Kernel, зависящий от ASP.NET Core. На него ссылаются хост и проекты `<Module>.Api`.
- Вне слоя `Api` ASP.NET Core запрещён. Исключения — `Microsoft.AspNetCore.Identity` и `Microsoft.AspNetCore.DataProtection` в слое `Infrastructure`: там хранилище пользователей и ключей модуля Identity (ADR-024).
- EF Core доступен в `Application` и `Infrastructure`, но не в `Domain` и `Contracts` (ADR-027).
- Все эти правила проверяет `ArchitectureTests`.

### Тесты
- Тесты бэкенда — четыре проекта, внутри каждого папки по модулям (`Events/`, `Identity/`).
- Unit-тесты фронтенда (`*.spec.ts`) лежат рядом с кодом, это соглашение Angular CLI и Vitest. Общее для нескольких тестов, например тестовый сервер, — в папке `testing/` рядом с ними; код приложения её не импортирует. В `tests/frontend/` только e2e.

### Документация
- Язык — верхний уровень: `docs/ru/…`, позже `docs/en/…` с той же структурой.
- Диаграммы общие для всех языков и лежат в `docs/diagrams/`.
- ADR — один файл на решение: `ADR-NNN-<краткое-название>.md`.
- Личные настройки Obsidian (`docs/.obsidian/workspace*.json`) не коммитятся.
