# Plan

Approved: 2026-12-19

Each item ends with a stop, a short report and the user's approval; only then it is committed.

## 1. API conventions

- **Status:** Pending
- **What:** Write `docs/ru/api/conventions.md`: routes and methods, success status codes, JSON
  format, pagination, search and sort parameters, `ProblemDetails` with `code` and `errors[]`,
  ErrorOr → HTTP status mapping, 404 for hidden resources, authentication from the client side.
  Add API versioning to `BACKLOG.md`.
- **Commit:** 

### Notes and decisions

- 

## 2. ADR-021: cookie authentication and CSRF

- **Status:** Pending
- **What:** Write `ADR-021-cookie-auth-csrf.md`: cookie parameters, 401/403 instead of redirects,
  antiforgery double-submit for JSON endpoints, the considered alternative. Add a row to
  `decisions/README.md` and a link in the authentication row of `overview.md`.
- **Commit:** 

### Notes and decisions

- 

## 3. ADR-012: endpoint wrapper

- **Status:** Pending
- **What:** Replace "Способ настройки обёртки опишем отдельно" in ADR-012 with the convention:
  `Map<Module>Endpoints()`, route group and OpenAPI tag per module, one file per endpoint next to
  its command or query, Kernel helper `ErrorOr → IResult`. Add an update note with the date.
- **Commit:** 

### Notes and decisions

- 

## 4. C# coding standards

- **Status:** Pending
- **What:** Write `docs/ru/development/coding-standards.md` for C#: naming, files and namespaces,
  nullable, `var`, records, `async` and `CancellationToken`, `TimeProvider`, UUID v7, ErrorOr and
  exceptions, error code naming, logging, comments, test naming. Link it from the docs table in
  `CLAUDE.md` if needed.
- **Commit:** 

### Notes and decisions

- 

## 5. `.editorconfig`

- **Status:** Pending
- **What:** Add `.editorconfig` in the repository root: common settings for all files and C#
  style, formatting and naming rules matching item 4.
- **Commit:** 

### Notes and decisions

- 
