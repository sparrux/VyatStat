# Plan

Approved: 2026-12-22

Issue: #54. Record only significant decisions: details may change at any time.

Decision from the planning interview:

- **Handlers that use the database are tested through the HTTP API**, not with a fake context or EF Core InMemory. The
  unit tests of `RegisterUserCommandHandler` are replaced by functional ones.

## 1. Kernel, Events and Identity

- **Status:** Done
- **What:** `IUnitOfWork`, `IEventsDbContext` and `IIdentityDbContext` instead of repositories and readers; ADR-027.

### Notes and decisions

- `IdentityModuleDbContext` cannot derive from `ModuleDbContext`, so both implement `Save` with `SaveUnitOfWorkAsync()`.
- `WithMembers()` does not load all roles of the event: no command needs them yet. The role commands (#24) will need
  their own method.
- `Kernel.Application` references EF Core Relational (for `AsSplitQuery`). Npgsql, which has `ILike`, comes with the
  first search in an `Application` project (#25).

## 2. Tests

- **Status:** Done
- **What:** integration tests on `IEventsDbContext`; the registration cases without an invite code, with an empty email
  and with a taken login through the HTTP API.
