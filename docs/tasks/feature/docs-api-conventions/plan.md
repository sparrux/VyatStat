# Plan

Approved: 2026-12-19

Each item ends with a stop, a short report and the user's approval; only then it is committed.

## 1. API conventions

- **Status:** Done
- **What:** Write `docs/ru/api/conventions.md`: routes and methods, success status codes, JSON
  format, pagination, search and sort parameters, `ProblemDetails` with `code` and `errors[]`,
  ErrorOr → HTTP status mapping, 404 for hidden resources, authentication from the client side.
  Add API versioning to `BACKLOG.md`.
- **Commit:** see git log, `docs(docs): describe http api conventions`

### Notes and decisions

Approved on 2026-12-19, in addition to the decisions in `task.md`:

- Enums are strings in camelCase (`"published"`).
- Create answers `201` with `Location` and `{ "id": "..." }`; actions, `PUT` and `DELETE` answer
  `204`. No `PATCH` in 0.1.0: edit forms send all editable fields with `PUT`.
- Path parameters are named by resource (`{eventId}`), nesting at most one level under an aggregate.
- Sorting by `sortBy` and `sortOrder=asc|desc`, date range by `from` and `to`; `id` is always the
  last sort key for a stable order.
- `pageSize` outside 1–100 is a `400`, not clamped; a page beyond the data returns empty `items`.
- Validation errors share the top-level code `Common.Validation`; codes without a module use the
  `Common.*` prefix.
- `409` for rules that depend on resource state, `400` for rules on the request data itself.
- `detail` never carries user text (developer hint in Development only); responses include `traceId`.
- Endpoints require authentication by default; anonymous access is opened explicitly.
- Left to task #16: the error code for a locked-out login, since a distinct code would reveal that
  the login exists.

## 2. ADR-021: cookie authentication and CSRF

- **Status:** Done
- **What:** Write `ADR-021-cookie-auth-csrf.md`: cookie parameters, 401/403 instead of redirects,
  antiforgery double-submit for JSON endpoints, the considered alternative. Add a row to
  `decisions/README.md` and a link in the authentication row of `overview.md`.
- **Commit:** see git log, `docs(docs): add adr for cookie authentication and csrf`

### Notes and decisions

Approved on 2026-12-19:

- Cookie names with the `__Host-` prefix: `__Host-VyatStat.Session`, `__Host-VyatStat.Antiforgery`;
  the readable token cookie is `XSRF-TOKEN`, as Angular expects.
- Other sessions end after a password change through the security stamp, checked every minute
  (the ASP.NET Core default is 30 minutes).
- Data Protection keys are stored in PostgreSQL (Identity schema), so sessions survive container
  updates and the keys are backed up with the database.
- The frontend gets the token with `GET /api/auth/antiforgery` (`204`) at startup; login and
  logout responses issue a new token.
- Invalid or missing token is `403` with code `Common.Antiforgery`; anonymous login and
  registration are checked too (login CSRF).
- No CORS; the Angular dev server proxies `/api`, so local development needs HTTPS.
- `conventions.md` updated: which responses come from infrastructure, where the token comes from.

## 3. ADR-012: endpoint wrapper

- **Status:** Done
- **What:** Replace "Способ настройки обёртки опишем отдельно" in ADR-012 with the convention:
  `Map<Module>Endpoints()`, route group and OpenAPI tag per module, one file per endpoint next to
  its command or query, Kernel helper `ErrorOr → IResult`. Add an update note with the date.
- **Commit:** see git log, `docs(docs): describe minimal api endpoint wrapper`

### Notes and decisions

Approved on 2026-12-19:

- New project `VyatStat.Kernel.Api` for the `ErrorOr → IResult` helper, `AntiforgeryFilter` and
  `PagedResponse<T>`: `Kernel.Application` stays free of ASP.NET Core. Added to
  `repository-structure.md` with its dependency rule. Created in #5, filled in #7/#9.
- "Next to its command" is not possible across projects: folders in `<Module>.Api` mirror the
  feature folders in `<Module>.Application`.
- Responses are read models from `Application`; a separate response DTO only when the shape
  differs. Request bodies are records in the endpoint file.
- The current user comes from `ICurrentUser` in Kernel, not from `HttpContext`.
- `WithSummary` is written in Russian.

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
