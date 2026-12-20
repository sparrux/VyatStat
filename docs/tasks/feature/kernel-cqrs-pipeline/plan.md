# Plan

Approved: 2026-12-20

Each item ends with a stop, a short report and the user's approval; only then it is committed.

## 1. Kernel.Application: CQRS interfaces

- **Status:** Done
- **What:** Create `Kernel.Application` (classlib, `RootNamespace` `VyatStat.Kernel.Application`),
  add to the solution, reference `Kernel.Domain`. Add `ICommand`, `ICommand<TResult>`,
  `IQuery<TResult>` and the handler interfaces with XML docs.
- **Commit:** see git log, `feat(kernel): add cqrs command and query interfaces`

### Notes and decisions

- Interfaces were first in `Cqrs/`; the user later laid out the project by folders (see item 3).
- The generic and non-generic forms of one name share a file (`ICommand.cs`,
  `ICommandHandler.cs`); approved by the user.
- `ICommandHandler<TCommand>` derives from `ICommandHandler<TCommand, Success>`, so endpoints
  inject the short form as in ADR-012.
- The user's `/Tests/` solution folder in `VyatStat.slnx` is kept.

## 2. Pipeline: logging and validation decorators

- **Status:** Done
- **What:** Logging and validation decorators for command and query handlers; mapping of
  FluentValidation failures to `Error.Validation` with `field` and params in metadata.
- **Commit:** see git log, `feat(kernel): add logging and validation pipeline steps`

### Notes and decisions

- The user merged queries into commands: `IQuery`, `IQueryHandler` and the query decorators are
  removed, queries are `Get<What>Query : ICommand<TResult>`. ADR-010 and the coding standards
  are updated. The interfaces committed in item 1 are changed in this item's commit.
- One validation decorator and one logging decorator; log messages through `[LoggerMessage]`
  (`CommandLog`). Read requests keep the names `Get<What>Query`.
- Validators run one after another (an async rule may use the scoped `DbContext`).
- Exceptions are logged in an exception filter that returns `false`, so they propagate with
  their stack; a cancelled request (`OperationCanceledException` with a cancelled token) is not
  logged. The global handler (item 5) logs the exception again.
- Duration is measured with `TimeProvider.GetTimestamp` / `GetElapsedTime`.
- Packages: FluentValidation 12.2.0, `Microsoft.Extensions.DependencyInjection.Abstractions` and
  `Microsoft.Extensions.Logging.Abstractions` 10.0.16. `InternalsVisibleTo` `UnitTests`.

## 3. Registration

- **Status:** Done
- **What:** `AddHandlers(assembly)`: scan handlers, register them wrapped in the decorators
  (logging outer, validation inner), register validators. Check it with a scratch handler.
- **Commit:** see git log, `feat(kernel): register handlers with the pipeline`

### Notes and decisions

- Folder layout by the user: `Pipeline/Commands/` (`ICommand`, `ICommandHandler`, logging
  decorator, `CommandLog`, adapter), `Pipeline/Validation/` (validation decorator, failure
  mapping), `Pipeline/ErrorMetadataKeys.cs`; `ServiceCollectionExtensions` in the project root.
  Namespaces follow the folders.
- `AddHandlers(assembly)`: own scan of `ICommandHandler<,>` and `IValidator<>` implementations
  (internal ones too), all scoped. The resolved handler is logging → validation → handler, built
  with `ActivatorUtilities`. For a command whose result is `Success` the short form
  `ICommandHandler<TCommand>` is registered through `CommandHandlerAdapter`.
- A second handler for the same command throws `InvalidOperationException` at startup.
- `TimeProvider.System` is added with `TryAddSingleton`; logging is registered by the host.
- Checked with a scratch console app: both forms resolve to the pipeline, valid → `Information`,
  invalid → handler not called, two errors, `Warning` with codes; exception → `Error` and
  rethrown; duplicate registration fails.
- The check showed `totalLength` (length of the entered value) in params; it is excluded too, so
  a password length does not leak.

## 4. Kernel.Api: ErrorOr → IResult

- **Status:** Done
- **What:** Create `Kernel.Api`, add to the solution. `ToOk`, `ToCreated`, `ToNoContent`,
  `ToProblem` by the status table, validation error body.
- **Commit:** see git log, `feat(kernel): map errorOr results to http results`

### Notes and decisions

- Types in `Kernel.Api/Responses/`: `ErrorOrResultExtensions`, `CreatedResponse`,
  `ValidationErrorItem`, `CommonErrorCodes`.
- `ToCreated` takes `Func<Guid, string>` that builds the location from the new id.
- `type`, `title` and `traceId` come from ASP.NET Core ProblemDetails defaults; non-validation
  errors always send `params` (empty `{}` when there is no metadata); `500` sends no `params`.
- Checked with a scratch app executing every result: 200, 201 + `Location` + `{id}`, 204, 400 with
  `errors`, 401/403/404/409 with `code` and `params`, mixed → first non-validation error, 500
  `Common.Unexpected`.
- Found: `DateTimeOffset` serializes as `+00:00`, not `Z`; fixed in item 5 (user's decision).

## 5. ProblemDetails and exception handler in the host

- **Status:** Done
- **What:** `ProblemDetails` customization (`traceId`, default `code` by status), global exception
  handler, wiring in `Api`. Check with `curl` against the running host (unknown route → 404
  ProblemDetails with `Common.NotFound`).
- **Commit:** see git log, `feat(api): add problem details, exception handler and utc json dates`

### Notes and decisions

- Host entry points: `services.AddKernelApi()` (ProblemDetails with default `code`, exception
  handler, JSON) and `app.UseKernelApi()` (`UseExceptionHandler`, `UseStatusCodePages`).
- New common codes: `Common.BadRequest`, `Common.Forbidden`, `Common.NotFound`,
  `Common.MethodNotAllowed` (plus `Common.Unauthorized`); other 4xx → `Common.BadRequest`,
  5xx → `Common.Unexpected` (`CommonErrorCodes.ForStatus`).
- In Development Minimal API throws `BadHttpRequestException` for malformed JSON instead of
  answering 400; the exception handler answers it with its own status in every environment and
  does not log it as an error.
- A cancelled client request is not handled (`OperationCanceledException` with `RequestAborted`).
- `DateTimeOffset` is written in UTC with `Z` (`UtcDateTimeOffsetJsonConverter`), decided by the
  user to be done here.
- Exceptions inside a command are logged twice (pipeline and handler); ASP.NET Core itself does
  not log a handled exception again.
- Checked with curl: real host — unknown route 404 `Common.NotFound` with W3C `traceId`; scratch
  host — 405 `Common.MethodNotAllowed`, exception 500 `Common.Unexpected` with `detail` only in
  Development, malformed JSON 400 `Common.BadRequest`, `Z` dates in bodies and `params`.

## 6. Docs and issues

- **Status:** Done
- **What:** ADR-010 section on the pipeline; conventions and coding standards if needed; task
  index; follow-ups in issues (#8 transaction decorator, #16 `AntiforgeryFilter`, #25
  `PagedResponse<T>`).
- **Commit:** see git log, `docs(docs): describe the cqrs pipeline and common error codes`

### Notes and decisions

- ADR-010: new section "Устройство pipeline" (registration, order of steps, logging, validation,
  transactions later).
- `conventions.md`: table of common codes with statuses; a response without its own code gets
  the common code by status.
- ADR-012 item 6: what `Kernel.Api` contains and the `AddKernelApi()` / `UseKernelApi()` calls.
- Issues: #8 transaction step, #9 enums as camelCase strings in `AddKernelApi()`, #16
  `AntiforgeryFilter` in `Kernel.Api` with `Common.Antiforgery`, #25 `PagedResponse<T>`.

## 7. Unit tests

- **Status:** Done
- **What:** After the user approves writing tests: decorators, registration, validation mapping,
  `ToProblem` and the other helpers, exception handler. Fill in `acceptance.md`.
- **Commit:** see git log, `test(kernel): add unit tests for the cqrs pipeline and kernel api`

### Notes and decisions

- New test packages (10.x line): `Microsoft.Extensions.Diagnostics.Testing` (fake logging),
  `Microsoft.Extensions.TimeProvider.Testing` (`FakeTimeProvider`); `UnitTests` references the
  ASP.NET Core shared framework, `Kernel.Application` and `Kernel.Api`.
- Pipeline tests use a real DI container after `AddHandlers` on the test assembly, so every
  test command has exactly one handler in that assembly.
- 73 tests in total, all passed; four deliberate bugs were each caught.
