# Acceptance

## Acceptance criteria

<!-- Checked when verified. -->

- [x] `dotnet build VyatStat.slnx` passes with zero warnings.
- [x] `Kernel.Domain` references only `ErrorOr` (no ASP.NET Core, EF Core or other
      projects).
- [x] A new entity gets a UUID v7 id; `Guid.NewGuid()` is not used.
- [x] Two entities of the same type with the same id are equal; different types or ids are not.
- [x] An aggregate collects raised domain events in order and clears them on
      `ClearDomainEvents()`.
- [x] `ISoftDeletable` exposes `DeletedAt` and is in Kernel.Domain.
- [x] Public Kernel types have XML documentation.
- [x] Docs no longer mention a `ValueObject` base type; coding standards describe domain types.
- [x] `dotnet test` runs the Kernel unit tests and they pass.

## Test cases

<!-- Filled in step 4. C# names: <Condition>_<Action>_<Result>. -->

Project `tests/backend/UnitTests/`, folder `Kernel/`.

| Test | Level | Covers |
|---|---|---|
| `EntityTests.NewEntity_Creating_IdIsVersion7` | Unit | Id is UUID v7 (ADR-002) |
| `EntityTests.TwoNewEntities_Creating_IdsAreDifferent` | Unit | Every entity gets its own id |
| `EntityTests.SameInstance_Comparing_IsEqual` | Unit | Reference equality |
| `EntityTests.SameTypeAndId_Comparing_AreEqual` | Unit | `Equals`, `==`, `!=`, `GetHashCode` for the same type and id (id set like EF Core materialization) |
| `EntityTests.SameTypeAndDifferentId_Comparing_AreNotEqual` | Unit | Different ids are not equal |
| `EntityTests.DifferentTypesAndSameId_Comparing_AreNotEqual` | Unit | Type is part of identity |
| `EntityTests.EntityAndNull_Comparing_AreNotEqual` | Unit | `null` on either side |
| `EntityTests.TwoNulls_Comparing_AreEqual` | Unit | `==` / `!=` with two `null` |
| `EntityTests.EntityAndOtherObject_Comparing_AreNotEqual` | Unit | `Equals(object)` with a non-entity |
| `AggregateRootTests.NewAggregate_Creating_HasNoDomainEvents` | Unit | Empty event list on creation |
| `AggregateRootTests.SeveralRaisedEvents_ReadingDomainEvents_ReturnsThemInRaiseOrder` | Unit | Events kept in raise order |
| `AggregateRootTests.RaisedEvents_ClearingDomainEvents_DomainEventsAreEmpty` | Unit | `ClearDomainEvents()` |
| `AggregateRootTests.ClearedEvents_RaisingNewEvent_DomainEventsHaveOnlyNewEvent` | Unit | Raising after clearing |
| `AggregateRootTests.NullEvent_Raising_ThrowsArgumentNullException` | Unit | `Raise(null)` is rejected and not recorded |
| `AggregateRootTests.RaisedEvent_CastingDomainEventsToCollection_CollectionIsReadOnly` | Unit | `DomainEvents` cannot be changed from outside |

`ISoftDeletable` and `IDomainEvent` have no behavior to test; the `SoftDelete` filter and
interceptor are tested in #8.

## How to verify

1. `dotnet build VyatStat.slnx` → 0 warnings, 0 errors.
2. `dotnet format VyatStat.slnx --verify-no-changes` → exit code 0.
3. `dotnet test --solution VyatStat.slnx` → 15 tests, all passed.
4. `dotnet list src/backend/Kernel/Kernel.Domain package` → only `ErrorOr` and the global
   banned API analyzer.

## Result

<!-- What was delivered, deviations from the plan, follow-ups (with BACKLOG links), PR link. -->

- Verified on 2026-12-19: build 0 warnings, format clean, 15 of 15 tests passed.
- `Kernel.Domain` with `Entity`, `AggregateRoot`, `IDomainEvent`, `ISoftDeletable`; `ErrorOr` 2.1.1.
- First test project `UnitTests`: xUnit v3 (`xunit.v3.mtp-v2` 4.0.4) on Microsoft.Testing.Platform,
  Shouldly 4.3.0. `global.json` sets `test.runner` to `Microsoft.Testing.Platform`, so
  `dotnet test` uses the native MTP mode of SDK 10 (`dotnet test --solution VyatStat.slnx`).
- Deviations: project names without the `VyatStat.` prefix (decided during the task, docs
  updated); test project named `UnitTests`.
- Follow-ups: #8 dispatches domain events and ignores `DomainEvents` in the EF model (written in
  the issue); #10 adds the other test projects (written in the issue).
- **Pull request:** #<number>
