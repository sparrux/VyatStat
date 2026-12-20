# Работа с Git

Процесс решения задач от Issue до Pull Request описан в [workflow](workflow.md).

## Ветки: git flow

| Ветка | Назначение | Создаётся от | Вливается в |
|---|---|---|---|
| `master` | Только релизные версии. Каждый коммит — релиз с тегом `vX.Y.Z` | — | — |
| `develop` | Интеграционная ветка: следующий релиз в работе | `master` | — |
| `feature/<scope>-<описание>` | Новая функциональность | `develop` | `develop` |
| `release/<X.Y.Z>` | Подготовка релиза: стабилизация, CHANGELOG, версия | `develop` | `master` и `develop` |
| `hotfix/<X.Y.Z>` | Срочное исправление в релизе | `master` | `master` и `develop` |

Имена веток пишутся латиницей в kebab-case: `feature/events-registration`, `feature/identity-invite-code`, `release/0.1.0`, `hotfix/0.1.1`.

Правила:
- В `master` напрямую не коммитим, только через Pull Request.
- В `develop` напрямую коммитятся только маленькие задачи и мелкие правки; крупная задача идёт через `feature/*` и Pull Request (см. [workflow](workflow.md)).
- Релиз фича-версии `0.x.0` проходит через ветку `release/0.x.0`. В ней же идёт этап подведения итогов и «вылизывания» версии (см. [ROADMAP](../product/ROADMAP.md)).
- После слияния `release/*` или `hotfix/*` в `master` ставится тег `vX.Y.Z` и обновляется `CHANGELOG.md`.

## Навыки агента

- `conventional-commit-message` — составляет сообщения коммитов по Conventional Commits.
- `git-flow-branch-creator` — подбирает тип и имя ветки git flow по изменениям.

Если навык расходится с этим документом (например, предлагает имя ветки `release-2.1.0` вместо `release/2.1.0`), действуют правила этого документа.

## Сообщения коммитов: Conventional Commits

Формат:

```
<type>(<scope>): <description>

[необязательное тело]

[необязательный футер]
```

- `description` — на английском, в повелительном наклонении, со строчной буквы, без точки в конце, до ~72 символов.
- Тело объясняет **зачем** сделано изменение, а не что именно (это видно в диффе).
- Несовместимое изменение помечается `!` после scope (`feat(api)!: ...`) или футером `BREAKING CHANGE: <описание>`.

### Типы

| Тип | Когда использовать |
|---|---|
| `feat` | Новая функциональность |
| `fix` | Исправление ошибки |
| `refactor` | Изменение кода без изменения поведения |
| `perf` | Оптимизация производительности |
| `test` | Добавление или исправление тестов |
| `docs` | Документация |
| `style` | Форматирование, без изменения логики |
| `build` | Сборка, зависимости, MSBuild, пакеты |
| `ci` | GitHub Actions и другие CI-настройки |
| `chore` | Прочее обслуживание (конфиги, .gitignore) |
| `revert` | Откат предыдущего коммита |

### Scope

Scope — область проекта, которую затрагивает изменение:
- модули бэкенда: `events`, `identity`, `storage`, `kernel`, `api`;
- фронтенд: `web` (приложение), `ui` (UI-библиотека), `i18n`;
- инфраструктура и прочее: `infra`, `ci`, `docs`, `deps`.

Если изменение затрагивает несколько областей, scope можно опустить: `chore: update gitignore`.

### Примеры

```
feat(auth): add JWT authentication
fix(users): resolve null reference exception
refactor(database): simplify repository implementation
perf(api): optimize response serialization
test(auth): add integration tests
docs(api): update Swagger documentation
```
