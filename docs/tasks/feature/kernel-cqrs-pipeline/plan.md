# Plan

Approved: 2026-12-20

Each item ends with a stop, a short report and the user's approval; only then it is committed.

## 1. Kernel.Application: CQRS interfaces

- **Status:** Pending
- **What:** Create `Kernel.Application` (classlib, `RootNamespace` `VyatStat.Kernel.Application`),
  add to the solution, reference `Kernel.Domain`. Add `ICommand`, `ICommand<TResult>`,
  `IQuery<TResult>` and the handler interfaces with XML docs.
- **Commit:** 

### Notes and decisions

- 

## 2. Pipeline: logging and validation decorators

- **Status:** Pending
- **What:** Logging and validation decorators for command and query handlers; mapping of
  FluentValidation failures to `Error.Validation` with `field` and params in metadata.
- **Commit:** 

### Notes and decisions

- 

## 3. Registration

- **Status:** Pending
- **What:** `AddHandlers(assembly)`: scan handlers, register them wrapped in the decorators
  (logging outer, validation inner), register validators. Check it with a scratch handler.
- **Commit:** 

### Notes and decisions

- 

## 4. Kernel.Api: ErrorOr → IResult

- **Status:** Pending
- **What:** Create `Kernel.Api`, add to the solution. `ToOk`, `ToCreated`, `ToNoContent`,
  `ToProblem` by the status table, validation error body.
- **Commit:** 

### Notes and decisions

- 

## 5. ProblemDetails and exception handler in the host

- **Status:** Pending
- **What:** `ProblemDetails` customization (`traceId`, default `code` by status), global exception
  handler, wiring in `Api`. Check with `curl` against the running host (unknown route → 404
  ProblemDetails with `Common.NotFound`).
- **Commit:** 

### Notes and decisions

- 

## 6. Docs and issues

- **Status:** Pending
- **What:** ADR-010 section on the pipeline; conventions and coding standards if needed; task
  index; follow-ups in issues (#8 transaction decorator, #16 `AntiforgeryFilter`, #25
  `PagedResponse<T>`).
- **Commit:** 

### Notes and decisions

- 

## 7. Unit tests

- **Status:** Pending
- **What:** After the user approves writing tests: decorators, registration, validation mapping,
  `ToProblem` and the other helpers, exception handler. Fill in `acceptance.md`.
- **Commit:** 

### Notes and decisions

- 
