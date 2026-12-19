# CLAUDE.md

Guidance for Claude Code (and other agents) working in this repository.

## Project

VyatStat is a web service for running a training group: planning and organizing events,
registering participants, and later keeping reports, the group treasury, files and media
in one place. Product description: `docs/ru/product/PRD.md`.

Current stage: specification is done, code has not been started yet. The first feature
version is **0.1.0** (Events + Identity + UI library), see `docs/ru/product/ROADMAP.md`.

## Documentation

All specification documents are in **Russian** under `docs/ru/`. Read the relevant ones
before designing or changing anything.

| Path | What |
|---|---|
| `docs/ru/product/` | `PRD.md`, `ROADMAP.md` (versions and scope), `BACKLOG.md` (deferred items) |
| `docs/ru/requirements/` | `FRS.md`, `NFR.md`, `USE_CASES.md` |
| `docs/ru/architecture/overview.md` | Architecture overview and the full tech stack |
| `docs/ru/architecture/modules.md` | Modules of the modular monolith |
| `docs/ru/architecture/data-models.md` | Domain model |
| `docs/ru/architecture/decisions/` | ADRs, one file per decision, index in `README.md` |
| `docs/ru/api/conventions.md` | HTTP API conventions: routes, JSON, pagination, errors, authentication |
| `docs/ru/development/` | Development workflow, C# coding standards, testing strategy, Git workflow, repository structure |
| `docs/diagrams/` | draw.io diagrams |

Rules:
- Write project documentation in `docs/ru/` in Russian. `README.md`, this file, task folders in
  `docs/tasks/`, commits, GitHub Issues and pull requests are in English.
- A new architectural decision gets its own `ADR-NNN-<slug>.md` and a row in `decisions/README.md`.
- Anything postponed "for later" is recorded in `docs/ru/product/BACKLOG.md` in the same change,
  with context and target version if known.
- Each `0.x.0` version ends with a review and polish pass before the next one starts.
- If code and docs disagree, raise it instead of silently picking one.

## Development workflow (mandatory)

Full description: `docs/ru/development/workflow.md`. Follow it for every task.

- **Where tasks live:** GitHub Issues in the project "VyatStat" (https://github.com/users/sparrux/projects/8),
  milestone per version, field **Stage** for the version stage. Version scope and stages are in
  `ROADMAP.md`; ideas without a version are in `BACKLOG.md`. The issue holds a short goal and a link
  to the task folder.
- **Task history:** every branch has a folder `docs/tasks/<branch>/` (e.g. `docs/tasks/feature/kernel-cqrs-pipeline/`)
  with `task.md`, `plan.md`, `acceptance.md` in English, from `docs/tasks/_template/`, listed in
  `docs/tasks/README.md`.
- **Algorithm for one task:**
  1. Take the next task of the current milestone in project order.
  2. Create a branch from `develop`. Check how the task is described in the docs. Ask the user
     about every gap or ambiguity, and say so if you doubt the plan. Write `task.md`, `plan.md`,
     `acceptance.md` in the task folder. Do not start until the user approves them; then commit
     the folder as the first commit of the branch.
  3. Work through the plan **one item at a time**. After each item stop and report briefly what
     was done. Wait for corrections or "ok". Only after the user's approval update the item's
     status and decisions in `plan.md`, commit the item, then move on to the next one.
  4. When all items are done, report it. Write tests only after the user checks the work and
     approves writing them (or when the user explicitly asks for tests at some earlier point).
     Record test cases, verification and the result in `acceptance.md`.
  5. Open a pull request into `develop` using `.github/PULL_REQUEST_TEMPLATE.md`
     (solution, what was done, links to docs and ROADMAP, test cases, how to verify,
     `Closes #N`). Write the PR title and description in English; the title follows Conventional
     Commits. Never merge it: the user merges pull requests.
- **Tests:** C# test names are `<Condition>_<Action>_<Result>` without the words Given/When/Then,
  e.g. `PublishedEvent_OpeningRegistration_RegistrationIsOpen`.
  Details: `docs/ru/development/testing-strategy.md`.

## Architecture in short

- **Backend:** .NET 10, ASP.NET Core Minimal API, modular monolith with DDD (ADR-001).
  Custom CQRS pipeline (ADR-010), ErrorOr for errors (ADR-011), FluentValidation,
  EF Core 10 + PostgreSQL 18 with one schema per module, UUID v7 ids (ADR-002),
  `TimeProvider` for time (ADR-009), .NET Aspire for local run and observability (ADR-013).
- **Frontend:** Angular (standalone, signals, zoneless), own UI library `@vyat/ui` on Angular CDK
  with Storybook (ADR-014), NgRx SignalStore (ADR-015), themes via design tokens with dark default
  (ADR-020), Mobile First, pnpm. Localization is postponed: 0.1.0 is Russian only (ADR-016).
- **Infrastructure:** one VPS with Docker Compose and Caddy (ADR-006), GitHub Actions, GHCR.
- **Tests:** xUnit v3, Testcontainers, Shouldly, ArchUnitNET; Vitest and Playwright on the frontend.

Module boundaries: a module references another module only through its `*.Contracts` project.
Target repository layout and dependency rules: `docs/ru/development/repository-structure.md`.

## Git

Details: `docs/ru/development/git-workflow.md`. That document wins over any skill defaults.

- **git flow:** `master` holds releases only (tagged `vX.Y.Z`), `develop` is the integration branch.
  Work in `feature/<scope>-<description>` from `develop`; `release/X.Y.Z`, `hotfix/X.Y.Z`.
- No direct commits to `master` or `develop`: changes go through pull requests.
- **Conventional Commits:** `<type>(<scope>): <description>`, English, imperative, lowercase,
  no trailing period. Scopes: `events`, `identity`, `storage`, `kernel`, `api`, `web`, `ui`,
  `i18n`, `infra`, `ci`, `docs`, `deps`.
- Line endings are LF everywhere (see `.gitattributes`).

## Agent skills

Project skills live in `.claude/skills/` (versions pinned in `skills-lock.json`). Do not edit
vendored skill files by hand; update them through the skills tooling.
