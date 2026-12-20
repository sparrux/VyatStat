# Kernel.Application: CQRS pipeline and ErrorOr

- **Issue:** #7
- **Branch:** `feature/kernel-cqrs-pipeline`
- **Version / stage:** 0.1.0 / A0. Foundation
- **Status:** In progress

## Problem

Modules need one way to write commands and queries, run cross-cutting steps around them
(logging, validation) and turn their `ErrorOr` results into HTTP responses. ADR-010 decides to
write CQRS ourselves, ADR-011 picks `ErrorOr`, ADR-012 and the API conventions describe the HTTP
side, but none of it exists in code. Without it the first module features (#15, #20) cannot start.

## Goal

A module declares a command or query, its handler and an optional FluentValidation validator,
registers its assembly with one call, and an endpoint gets a handler wrapped in logging and
validation. `ErrorOr` results become typed HTTP results and `ProblemDetails` exactly as the API
conventions describe, including validation errors and unexpected exceptions.

## Scope

### Kernel.Application (`src/backend/Kernel/Kernel.Application/`, namespace `VyatStat.Kernel.Application`)

- References `Kernel.Domain`, FluentValidation and the `Microsoft.Extensions.*` abstractions
  (DI, logging). No ASP.NET Core.
- Interfaces:
  - `ICommand<TResult>` for commands and queries, `ICommand` (= `ICommand<Success>`);
  - `ICommandHandler<TCommand, TResult>`, `ICommandHandler<TCommand>` (result `Success`);
    `Handle(command, cancellationToken)` returns `Task<ErrorOr<TResult>>`.
  - Queries have no interface of their own (decided during item 2, ADR-010 updated): they are
    `Get<What>Query : ICommand<TResult>`.
- Pipeline of decorators around every handler, outer to inner:
  1. **Logging:** `Information` with the request type name and duration on success; `Warning`
     with the error codes when the result has errors; `Error` with the exception, which is
     rethrown. Request contents are not logged (no passwords or codes in logs).
  2. **Validation:** runs every `IValidator<TCommand>` registered for the command or query. Failures become `Error.Validation` with the validator's error code and the
     handler is not called. All failures are returned, not the first one.
- Validation failure → `Error.Validation`: `code` = `ErrorCode` of the rule, `description` = the
  FluentValidation message (logs only), `metadata` = the message placeholders with camelCase keys
  (`minLength`, `maxLength`) **except** `PropertyName`, `PropertyValue`, `PropertyPath` and
  `TotalLength`, plus the
  reserved key `field`: the property path in camelCase (`schedule.endsAt`, `roles[0].name`).
- Registration: `services.AddHandlers(assembly)` finds all handler implementations in a module
  assembly by a small own scan (no Scrutor), registers them scoped, wraps each in the decorators,
  and registers the validators of the same assembly.

### Kernel.Api (`src/backend/Kernel/Kernel.Api/`, namespace `VyatStat.Kernel.Api`)

- References `Kernel.Application` and the ASP.NET Core shared framework.
- `ErrorOr → IResult` extensions: `ToOk()`, `ToCreated(location)` (body `{ "id": ... }` per the
  conventions), `ToNoContent()`, `ToProblem()`, returning `TypedResults` so OpenAPI sees them.
- `ToProblem()` by the status table of the API conventions:
  - all errors `Validation` → `400`, `code` = `Common.Validation`, `errors` = list of
    `{ field, code, params }` (`field` from metadata, empty string if absent);
  - otherwise the first error: its type gives the status, `code` = `Error.Code`, `params` =
    metadata;
  - `Failure` and `Unexpected` → `500` with `Common.Unexpected`, no details.
- `ProblemDetails` for every error response (`AddProblemDetails` customization): `traceId`
  always; `code` always — if a response has none (404 of an unknown route, 401, 405), a common
  code by status is added (`Common.NotFound`, `Common.Unauthorized`, …).
- Global exception handler (`IExceptionHandler`): logs the exception, returns `500` with
  `Common.Unexpected`; `detail` only in Development.
- Host `Api`: calls the Kernel.Api registration and `UseExceptionHandler`/`UseStatusCodePages`.

### Other

- `Directory.Packages.props`: FluentValidation and the needed `Microsoft.Extensions.*` packages.
- Both projects in `VyatStat.slnx`.
- Docs (Russian): ADR-010 gets a section on how the pipeline is built (interfaces, order of
  decorators, registration); `conventions.md` — the list of common codes if new ones appear;
  `coding-standards.md` if a rule changes.
- Unit tests in `UnitTests/Kernel/` after the user approves writing them.

## Out of scope

- Transaction decorator: with the first `DbContext` (#8) or the first command that needs it.
- Domain event dispatching: #8.
- `AntiforgeryFilter`: authentication task (#16, ADR-021). `ICurrentUser`: Identity tasks.
- `PagedResponse<T>` and list parameters: #25.
- OpenAPI and Scalar: #9. Functional tests through HTTP: #10.
- Tracing spans per command (`ActivitySource`): not needed now, ASP.NET Core spans are enough.

## References

- ADR-010 (CQRS pipeline), ADR-011 (ErrorOr), ADR-012 (Minimal API), ADR-016 (error codes)
- `docs/ru/api/conventions.md` (errors, status table, validation errors)
- `docs/ru/development/coding-standards.md` (errors, validation, logging)
- `docs/ru/development/repository-structure.md`
- `docs/ru/product/ROADMAP.md`: 0.1.0, stage A0

## Open questions

Resolved on 2026-12-19:

- Registration → own small scan in Kernel (`AddHandlers(assembly)`), no Scrutor.
- Kernel.Api scope → `ErrorOr → IResult` helpers, global exception handler and `ProblemDetails`
  with `code` and `traceId`; `AntiforgeryFilter` and `PagedResponse<T>` later.
- Validation `params` → all placeholders except `PropertyName`, `PropertyValue`, `PropertyPath`;
  `TotalLength` excluded too after the check in item 3.
- Logging → `Information` / `Warning` / `Error`.

Approved with the spec on 2026-12-20:

- `ICommand` is `ICommand<Success>`.
- Validation runs for queries too.

Decided on 2026-12-20 during item 2:

- `IQuery` and `IQueryHandler` are merged into `ICommand<TResult>` and `ICommandHandler`: the
  interfaces were the same. One logging and one validation decorator.
- Reserved metadata key `field` for validation errors; other metadata keys are `params`.
- Mixed errors (validation and others) → the first non-validation error wins.
