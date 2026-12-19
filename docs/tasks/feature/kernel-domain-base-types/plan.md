# Plan

Approved: 2026-12-19

Each item ends with a stop, a short report and the user's approval; only then it is committed.

## 1. Kernel.Domain project and base types

- **Status:** Done
- **What:** Create the Kernel.Domain project with `dotnet new classlib`, add it
  to `VyatStat.slnx`, reference `ErrorOr` (version in `Directory.Packages.props`). Add `Entity`,
  `AggregateRoot`, `IDomainEvent`, `ISoftDeletable` with XML docs. Build with zero warnings.
- **Commit:** see git log, `feat(kernel): add base domain types`

### Notes and decisions

- The user renamed the project to `src/backend/Kernel/Kernel.Domain/Kernel.Domain.csproj`
  (no `VyatStat.` prefix, like `Api`, `AppHost`, `ServiceDefaults`); the namespace stays
  `VyatStat.Kernel.Domain` through `RootNamespace`. The assembly name is `Kernel.Domain`.
- `ErrorOr` 2.1.1, in a new "Kernel" group of `Directory.Packages.props`.
- `Entity` has one protected constructor that generates the id. EF Core materialization calls it
  and then overwrites `Id` with the stored value, so no separate constructor for EF is needed.
- Equality: same runtime type and same `Id`; `==` / `!=` follow `Equals`. EF proxies are not used
  (lazy loading is off), so `GetType()` is safe.
- `AggregateRoot.Raise` rejects `null`; `DomainEvents` is a read-only view in raise order.
- Follow-up for #8: the base `DbContext` must ignore `AggregateRoot.DomainEvents` in the model.

## 2. Docs and issues

- **Status:** Pending
- **What:** Remove `ValueObject` from Kernel.Domain in `repository-structure.md`; add a
  "Domain types" note to `coding-standards.md`. Update issues #6, #8, #10 as listed in
  `task.md`.
- **Commit:** 

### Notes and decisions

- 

## 3. VyatStat.UnitTests and Kernel tests

- **Status:** Pending
- **What:** After the user approves writing tests (workflow step 4): create
  `tests/backend/VyatStat.UnitTests/` (xUnit v3, Shouldly, versions in
  `Directory.Packages.props`), add it to the solution, write tests for `Entity` and
  `AggregateRoot` in `Kernel/`, fill in `acceptance.md`.
- **Commit:** 

### Notes and decisions

- 
