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
| `docs/ru/requirements/` | `FRS.md`, `NFR.md`, `USE_CASES.md`, `SCREENS.md` (pages and their behaviour) |
| `docs/ru/architecture/overview.md` | Architecture overview and the full tech stack |
| `docs/ru/architecture/modules.md` | Modules of the modular monolith |
| `docs/ru/architecture/data-models.md` | Domain model |
| `docs/ru/architecture/decisions/` | ADRs, one file per decision, index in `README.md` |
| `docs/ru/api/conventions.md` | HTTP API conventions: routes, JSON, pagination, errors, authentication |
| `docs/ru/development/` | Development workflow, C# and frontend coding standards, testing strategy, Git workflow, repository structure |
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
- **Goal:** solve the task, keep documentation to the minimum it needs.
- **Algorithm for one task:**
  1. The user states the task. "Continue the work" means: first finish the current unfinished
     task, then take the next GitHub Issue of the current milestone in project order.
  2. Plan together as an interview: check the docs, ask clarifying questions until none are left,
     say so if you doubt the plan. Then start working without a further approval step.
  3. **Large task:** branch `feature/*` from `develop` and a folder `docs/tasks/<branch>/` listed in
     `docs/tasks/README.md`, with only `plan.md` (add `task.md` only if the task was not discussed).
     **Small task or minor fix:** commit straight to `develop`, no branch, folder or PR.
  4. Implement without stopping after every item. The user may change things along the way, so do
     not document details; keep only significant decisions in `plan.md`. The user checks the result.
  5. Review your own changes and fix what you find.
  6. Write tests after the review.
  7. For a large task, open a pull request into `develop` using `.github/PULL_REQUEST_TEMPLATE.md`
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
  with Storybook (ADR-014), state in services with signals (ADR-015), light and dark themes via design tokens, system default
  (ADR-020), Mobile First, pnpm. Localization is postponed: 0.1.0 is Russian only (ADR-016).
- **Infrastructure:** one VPS with Docker Compose and Caddy (ADR-006), GitHub Actions, GHCR.
- **Tests:** xUnit v3, Testcontainers, Shouldly, ArchUnitNET; Vitest and Playwright on the frontend.

Module boundaries: a module references another module only through its `*.Contracts` project.
Target repository layout and dependency rules: `docs/ru/development/repository-structure.md`.

## Git

Details: `docs/ru/development/git-workflow.md`. That document wins over any skill defaults.

- **git flow:** `master` holds releases only (tagged `vX.Y.Z`), `develop` is the integration branch.
  Work in `feature/<scope>-<description>` from `develop`; `release/X.Y.Z`, `hotfix/X.Y.Z`.
- No direct commits to `master`. Only small tasks and minor fixes go straight to `develop`;
  large tasks go through a `feature/*` branch and a pull request.
- **Conventional Commits:** `<type>(<scope>): <description>`, English, imperative, lowercase,
  no trailing period. Scopes: `events`, `identity`, `storage`, `kernel`, `api`, `web`, `ui`,
  `i18n`, `infra`, `ci`, `docs`, `deps`.
- Line endings are LF everywhere (see `.gitattributes`).

## Agent skills

Project skills live in `.claude/skills/` (versions pinned in `skills-lock.json`). Do not edit
vendored skill files by hand; update them through the skills tooling.
