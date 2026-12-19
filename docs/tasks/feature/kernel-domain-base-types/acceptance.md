# Acceptance

## Acceptance criteria

<!-- Checked when verified. -->

- [ ] `dotnet build VyatStat.slnx` passes with zero warnings.
- [ ] `VyatStat.Kernel.Domain` references only `ErrorOr` (no ASP.NET Core, EF Core or other
      projects).
- [ ] A new entity gets a UUID v7 id; `Guid.NewGuid()` is not used.
- [ ] Two entities of the same type with the same id are equal; different types or ids are not.
- [ ] An aggregate collects raised domain events in order and clears them on
      `ClearDomainEvents()`.
- [ ] `ISoftDeletable` exposes `DeletedAt` and is in Kernel.Domain.
- [ ] Public Kernel types have XML documentation.
- [ ] Docs no longer mention a `ValueObject` base type; coding standards describe domain types.
- [ ] `dotnet test` runs the Kernel unit tests and they pass.

## Test cases

<!-- Filled in step 4. C# names: <Condition>_<Action>_<Result>. -->

| Test | Level | Covers |
|---|---|---|
|  |  |  |

## How to verify

1. 

## Result

<!-- What was delivered, deviations from the plan, follow-ups (with BACKLOG links), PR link. -->

- **Pull request:** #<number>
