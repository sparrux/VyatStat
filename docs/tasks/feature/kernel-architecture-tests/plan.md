# Plan

Approved: 2026-12-20

Issue: #10. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **Module rules are generic.** They find modules by project name (`<Module>.<Layer>`) and pass while there are no
  modules; a new module is checked once the host references it, with no changes in the tests.
- **Project references are checked from `.csproj` files**, not only type dependencies: the compiler drops a reference
  that no code uses.
- **FunctionalTests are smoke tests for now**: health, OpenAPI and Scalar by environment, ProblemDetails. PostgreSQL via
  Testcontainers comes with the first endpoints that use the database (BACKLOG, #20).
- **The misplaced EF model snapshot from #8 is fixed here.**

## 1. EF model snapshot of the integration test model

- **Status:** Done
- **What:** move `TestDbContextModelSnapshot.cs` next to its migrations.
- **Commit:** see git log, `fix(kernel): move the test model snapshot next to its migrations`

### Notes and decisions

- With the snapshot in place, `dotnet ef migrations add` updates it there (checked with a throwaway migration).

## 2. ArchitectureTests

- **Status:** Done
- **What:** `.csproj` checks (names, `RootNamespace`, allowed `ProjectReference`, every project's assembly is loaded) and
  ArchUnitNET rules (layers, Contracts between modules, nothing depends on the host, ASP.NET Core only in `Api`,
  EF Core not in `Domain` and `Contracts`).
- **Commit:** see git log, `test(kernel): add architecture tests`

### Notes and decisions

- The allowed references are made concrete in `repository-structure.md`: other modules' `Contracts` from `Application`
  and `Infrastructure` only; a module layer references the same or a lower Kernel layer.
- The test project references `Kernel.Infrastructure` directly: until the first module nothing in the host does.
- No namespace test: IDE0130 already enforces namespace = `RootNamespace` + folder, and `RootNamespace` is checked.
- Module-wide rules are facts, not theories: xUnit v3 fails a theory without data.
- Checked by planting violations (Api → Infrastructure reference and type, EF Core in Domain): the rules fail.

## 3. FunctionalTests

- **Status:** Done
- **What:** `WebApplicationFactory<Program>` in Development and Production, host smoke tests.
- **Commit:** see git log, `test(api): add functional tests project`
