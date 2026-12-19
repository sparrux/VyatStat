# Plan

Approved: 2026-12-19

Each item ends with a stop, a short report and the user's approval; only then it is committed.

## 1. Kernel.Domain project and base types

- **Status:** Pending
- **What:** Create `src/backend/Kernel/VyatStat.Kernel.Domain/` with `dotnet new classlib`, add it
  to `VyatStat.slnx`, reference `ErrorOr` (version in `Directory.Packages.props`). Add `Entity`,
  `AggregateRoot`, `IDomainEvent`, `ISoftDeletable` with XML docs. Build with zero warnings.
- **Commit:** 

### Notes and decisions

- 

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
