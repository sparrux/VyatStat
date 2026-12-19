# API conventions and coding standards

- **Issue:** #4
- **Branch:** `feature/docs-api-conventions`
- **Version / stage:** 0.1.0 / A0. Foundation
- **Status:** In progress

## Problem

No code exists yet, and the rules every endpoint and every C# file must follow are not written
down. ADR-011 says errors become `ProblemDetails`, ADR-012 postpones "how the endpoint wrapper is
set up", ADR-016 requires error codes instead of texts, and the stack names cookie authentication,
but routes, pagination, the error body, status codes, CSRF protection, JSON format and C# style
are undefined. Without them the first modules (Kernel, Identity, Events) would each invent their
own, and the generated frontend client would inherit the inconsistency.

## Goal

Before task #5 starts, the repository has one agreed description of:
- the HTTP API contract: routes, JSON, pagination, errors and status codes;
- authentication by cookie and CSRF protection, recorded as an ADR;
- how Minimal API endpoints wrap CQRS (closing the open point in ADR-012);
- C# coding standards, enforced where possible by `.editorconfig`.

## Scope

- `docs/ru/api/conventions.md` (Russian):
  - routes: prefix `/api`, no version segment; kebab-case; plural resource nouns; nested
    resources (`/api/events/{id}/members`); state-changing actions as `POST` sub-resources
    (`POST /api/events/{id}/publish`); HTTP methods and success status codes (200, 201 with
    `Location`, 204);
  - JSON: camelCase, enums as strings, instants as ISO 8601 UTC with `Z`, local date-time plus
    `timeZoneId` for event input (ADR-019), ids as UUID strings, `null` fields are serialized;
  - pagination: offset, `page` (from 1) and `pageSize` (default 20, max 100); response
    `{ items, page, pageSize, totalCount }`; search and sort query parameters;
  - errors: RFC 9457 `ProblemDetails` with extension `code` (ErrorOr `Error.Code`, format
    `Module.Area.Reason`); validation errors in `errors[]` as `{ field, code, params }`;
    mapping Validation → 400, Unauthorized → 401, Forbidden → 403, NotFound → 404,
    Conflict → 409, unexpected exception → 500 without details;
  - resources the user may not see (closed events, drafts) answer 404, not 403;
  - authentication from the client's point of view: cookie, 401/403 instead of redirects,
    `X-XSRF-TOKEN` header.
- New `ADR-021` (Russian): authentication by ASP.NET Core Identity cookie (HttpOnly, Secure,
  `SameSite=Strict`, 30 days with sliding expiration) and CSRF protection by antiforgery
  double-submit (`XSRF-TOKEN` cookie, `X-XSRF-TOKEN` header, endpoint filter for JSON endpoints);
  considered alternative: `SameSite=Strict` plus `Origin` check only. Row in `decisions/README.md`,
  link from `overview.md`.
- Update `ADR-012`: each module exposes `Map<Module>Endpoints()` with a route group and an
  OpenAPI tag; one file per endpoint next to its command or query; a Kernel helper turns
  `ErrorOr` into `IResult`.
- `docs/ru/development/coding-standards.md` (Russian), C# only: naming, file and namespace layout,
  nullable, `var`, records and immutability, `async` and `CancellationToken`, `TimeProvider` and
  UUID v7 usage, ErrorOr instead of exceptions for expected errors, error code naming, logging,
  comments, test naming (`<Condition>_<Action>_<Result>`, link to testing strategy).
- `.editorconfig` in the repository root: common settings (UTF-8, LF, final newline, indentation
  per file type) and C# style and naming rules matching `coding-standards.md`.
- `BACKLOG.md`: API versioning, with the reason it is not needed in 0.1.0.

## Out of scope

- Analyzers, `TreatWarningsAsErrors` and other MSBuild settings: task #5 (`Directory.Build.props`).
- Any code, including the `ErrorOr → IResult` helper: tasks #6–#9.
- Frontend coding standards (TypeScript, Angular, ESLint, Prettier): task #26.
- OpenAPI and Scalar setup: task #9.
- Exact list of error codes per module: written in each module's task.
- API versioning: recorded in BACKLOG.

## References

- `docs/ru/architecture/overview.md`
- ADR-002 (UUID v7), ADR-009 (`TimeProvider`), ADR-010 (CQRS), ADR-011 (ErrorOr),
  ADR-012 (Minimal API), ADR-016 (error codes), ADR-018 (soft delete), ADR-019 (time zones)
- `docs/ru/requirements/USE_CASES.md`: lists and pagination, sign-in and session, invite
  registration (generic error), lockout (no login disclosure)
- `docs/ru/development/repository-structure.md`, `docs/ru/development/testing-strategy.md`
- `docs/ru/product/ROADMAP.md`: 0.1.0, stage A0

## Open questions

All resolved on 2026-12-19:

- Where the result lives → `docs/ru/api/conventions.md`, `docs/ru/development/coding-standards.md`,
  update of ADR-012, new ADR-021 for cookie and CSRF.
- `.editorconfig` → in this task; analyzers in #5.
- Scope of standards → C# only; frontend in #26.
- Route versioning → none, `/api/...`; versioning goes to BACKLOG.
- Pagination → offset, `page`/`pageSize`, default 20, max 100.
- Error body and status codes → RFC 9457 with `code`, `errors[]` with `field`, `code`, `params`;
  Validation 400, Unauthorized 401, Forbidden 403, NotFound 404, Conflict 409, 500 without details.
- Hidden resources → 404.
- CSRF → `SameSite=Strict` cookie plus antiforgery double-submit.
- JSON → camelCase, string enums, UTC with `Z`, UUID strings, `null` fields serialized.
- Endpoint wrapper → `Map<Module>Endpoints()`, one file per endpoint, Kernel `ErrorOr → IResult`.
