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

- **Status:** Done
- **What:** Write `docs/ru/development/coding-standards.md` for C#: naming, files and namespaces,
  nullable, `var`, records, `async` and `CancellationToken`, `TimeProvider`, UUID v7, ErrorOr and
  exceptions, error code naming, logging, comments, test naming. Link it from the docs table in
  `CLAUDE.md` if needed.
- **Commit:** see git log, `docs(docs): add c# coding standards`

### Notes and decisions

Approved on 2026-12-19:

- Comments and log messages are in English, like identifiers.
- Code is organized by feature: a command, its handler and validator share one folder.
- `Async` suffix on async methods, except `Handle` of CQRS handlers and endpoints. Read models are
  `<Entity>Details` and `<Entity>Summary`; aggregate errors are `<Aggregate>Errors`.
- Classes are `sealed` by default. Records for commands, queries, read models, request bodies and
  value objects. Primary constructors for services only.
- Default access modifiers are omitted (no `internal` on top-level types, no `private` on members);
  `private` on a property accessor stays. Requested by the user.
- Visibility: `public` for what other projects use (sibling projects of the module, the host,
  `*.Contracts`); `internal` for implementation details inside a project. Module isolation comes
  from ArchitectureTests, not from modifiers. This fixes the first draft, which made all module
  types `internal` and would not compile across the module's projects.
- Banned: `DateTime.Now`, `DateTime.UtcNow`, `DateTimeOffset.Now`, `Guid.NewGuid()`; the analyzer
  for this is set up in #5.
- Every FluentValidation rule has an explicit error code and no message text; limits are domain
  constants shared by validators and EF configuration.
- No secrets in logs; command logging is done by the pipeline.
- Braces always, lines up to 120 characters, `TODO` only with an issue link.
- `CLAUDE.md` docs table links the API conventions and the coding standards.

## 5. `.editorconfig`

- **Status:** Done
- **What:** Add `.editorconfig` in the repository root: common settings for all files and C#
  style, formatting and naming rules matching item 4, including
  `dotnet_style_require_accessibility_modifiers = omit_if_default`.
- **Commit:** see git log, `chore: add editorconfig with c# style rules`

### Notes and decisions

Approved on 2026-12-19:

- Unambiguous rules are `warning` (they become build errors in #5); subjective ones (`var`,
  primary constructors, collection expressions, pattern matching) are `suggestion`.
- `CA1707` is off under `tests/**` for `<Condition>_<Action>_<Result>` names.
- `.claude/skills/**` is excluded (all settings `unset`); Markdown keeps trailing spaces;
  `.cmd`/`.bat` use CRLF as in `.gitattributes`.
- Checked by building a scratch project on .NET SDK 11 with `EnforceCodeStyleInBuild`: a file
  that follows the standards builds clean; violations report IDE0161, IDE0040, IDE1006, IDE0011,
  IDE0044. IDE0003 (`this.`) is not reported in the build, only in the IDE: recheck in #5.
- Not expressible in `.editorconfig`: the `Async` suffix (exception for `Handle`) and member order.
- #5 needs `EnforceCodeStyleInBuild=true` and `GenerateDocumentationFile=true` (for IDE0005).
