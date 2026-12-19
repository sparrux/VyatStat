# Kernel.Domain: base domain types

- **Issue:** #6
- **Branch:** `feature/kernel-domain-base-types`
- **Version / stage:** 0.1.0 / A0. Foundation
- **Status:** In progress

## Problem

The backend skeleton (#5) has a host but no Kernel. Every module domain (Events #18, Identity
#15–#17) needs the same base types: entities with UUID v7 ids, aggregate roots that collect
domain events, and a soft delete contract that the module `DbContext` (#8) can find by
convention. Without a shared Kernel each module would invent its own.

## Goal

`Kernel.Domain` exists in the solution, has no dependency on infrastructure or
ASP.NET Core, and gives modules `Entity`, `AggregateRoot`, `IDomainEvent` and `ISoftDeletable`.
The build passes with zero warnings and the base types are covered by unit tests in a new
`UnitTests` project.

## Scope

- Project `src/backend/Kernel/Kernel.Domain/` (class library, namespace
  `VyatStat.Kernel.Domain` through `RootNamespace`), added to `VyatStat.slnx`.
- `Entity`: abstract base class with `Guid Id { get; private set; }`, created in the protected
  constructor with `Guid.CreateVersion7()` (ADR-002). Equality by type and `Id` (`Equals`,
  `GetHashCode`, `==`, `!=`). A protected parameterless path for EF Core materialization keeps
  the id read from the database.
- `IDomainEvent`: marker interface. Concrete events are `sealed record` in module domains.
- `AggregateRoot : Entity`: holds domain events raised by the aggregate:
  `IReadOnlyCollection<IDomainEvent> DomainEvents`, `protected void Raise(IDomainEvent)`,
  `void ClearDomainEvents()`. Dispatching is not part of this task (see Out of scope).
- `ISoftDeletable`: `DateTimeOffset? DeletedAt { get; }` (ADR-018). The value is set by domain
  methods that take `now`; the interface does not set time itself.
- `ErrorOr` package referenced by `Kernel.Domain`, so module domains get it
  transitively (ADR-011: domain methods return `ErrorOr<T>`). Version in
  `Directory.Packages.props`.
- XML documentation for every public Kernel type (coding standards).
- Value objects: **no base type**. They are `sealed record` (coding standards). Docs updated:
  `repository-structure.md` no longer lists `ValueObject` in Kernel.Domain; `coding-standards.md`
  gets a short "Domain types" note (entity equality by id, value objects as records, records
  with collections need their own equality).
- Project naming (decided after item 1): Kernel and module projects have no `VyatStat.` prefix
  (`Kernel.Domain`, `Events.Domain`); folder, `.csproj` and assembly use that name, the namespace
  keeps the prefix through `RootNamespace`. Test projects too (`UnitTests`). `repository-structure.md`,
  `coding-standards.md`, `testing-strategy.md` and ADR-012 updated.
- Test project `tests/backend/UnitTests/` (xUnit v3, Shouldly), folder `Kernel/`, in the
  solution. It is the first test project; #10 adds the other three and the ArchitectureTests.
- `docs/tasks/README.md`: `feature/infra-backend-skeleton` → Done, new row for this task.
- Issue updates: #6 goal without `ValueObject`; #8 gets "dispatch domain events after
  SaveChanges"; #10 notes that `UnitTests` already exists.

## Out of scope

- Domain event dispatching: #8, in-process, from the `SaveChanges` interceptor of the base module
  `DbContext` after the changes are saved. Handlers interface (`IDomainEventHandler<T>`) is
  decided there.
- Strongly typed ids: not used, ids are plain `Guid` (data-models.md).
- Integration events between modules (`*.Contracts`): when the first cross-module case appears.
- Audit fields (`CreatedAt` etc.) in base types: each entity declares its own, as data-models.md
  lists them per entity.
- Integration, Architecture and Functional test projects, ArchUnitNET rules: #10.
- `Kernel.Application`, `Kernel.Infrastructure`, `Kernel.Api`: #7, #8.

## References

- `docs/ru/development/repository-structure.md`
- `docs/ru/development/coding-standards.md` (types and immutability, time and ids)
- `docs/ru/development/testing-strategy.md`
- `docs/ru/architecture/data-models.md` (general rules)
- ADR-002 (UUID v7), ADR-011 (ErrorOr), ADR-018 (soft delete)
- `docs/ru/product/ROADMAP.md`: 0.1.0, stage A0

## Open questions

Resolved on 2026-12-19:

- Value objects → no base type, `sealed record`.
- Id generation → in the `Entity` constructor with `Guid.CreateVersion7()`, plain `Guid`.
- Domain event dispatching → #8, `SaveChanges` interceptor.
- Unit tests → create `UnitTests` in this task.
- `ErrorOr` → referenced from `Kernel.Domain`, not from each module domain.
- Entity equality → by type and `Id`.
