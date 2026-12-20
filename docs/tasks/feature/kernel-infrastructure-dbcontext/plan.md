# Plan

Approved: 2026-12-20

Issue: #8. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **Domain events are dispatched before saving**, inside `SaveChangesAsync` of the module
  `DbContext`: handlers change tracked entities, and everything is saved in one transaction.
  This replaces "after the changes are saved" from #6. The transaction step of the pipeline
  (ADR-010) is not needed now and goes to BACKLOG. Handlers have no external side effects.
- **Migrations are applied at startup**, for each module `DbContext`, before the API serves requests.
- **IntegrationTests are created in this task** (Testcontainers, PostgreSQL 18); #10 adds the rest.
- snake_case names (EFCore.NamingConventions), the migrations history table in the module schema.
- The model conventions are also `ModelBuilder` extensions, so Identity can use them from an
  `IdentityDbContext`.

## 1. ModuleDbContext, soft delete, domain events

- **Status:** Done
- **What:** `Kernel.Infrastructure` project. Base `ModuleDbContext` with schema per module;
  conventions: ignore `AggregateRoot.DomainEvents`, named `SoftDelete` query filter for
  `ISoftDeletable`. Interceptor that turns `Deleted` into a soft delete. `IDomainEventHandler<T>`
  in `Kernel.Application`, registered by `AddHandlers`; dispatch in `SaveChangesAsync`.
- **Commit:** see git log, `feat(kernel): add module dbcontext, soft delete and domain event dispatch`

### Notes and decisions

- Dispatch and soft delete are two `SaveChanges` interceptors added by `AddModuleDbContext` (events first),
  not an override in `ModuleDbContext`: Identity gets them without deriving from it.
- The schema is named once by `IModuleDbContext.Schema` (static abstract): the registration needs it for the
  migrations history table (EF does not put it in the default schema by itself, the tests caught it), and the
  context passes it to the `ModuleDbContext` constructor.
- A removed `ISoftDeletable` becomes `Modified`, not `Unchanged`, so other changes in the same save are kept;
  owned entities of it stay too.
- `SaveChanges()` (sync) throws when there are events to dispatch. More than 10 dispatch rounds throw.
- `IDomainEventHandler` keeps its name; CA1711 is suppressed on it.

## 2. Registration, startup migrations, background jobs, AppHost

- **Status:** Done
- **What:** `AddModuleDbContext<TContext>(connectionName)` on the host builder with Aspire
  enrichment; hosted service that migrates each module context at startup; base periodic
  background job (ADR-009); PostgreSQL 18 in the AppHost.
- **Commit:** see git log, `feat(infra): add postgresql to the apphost and pin dotnet-ef`

### Notes and decisions

- The migrator only calls `MigrateAsync`; EF Core logs the applied migrations.
- At design time (`EF.IsDesignTime`) the connection string is not required, so `dotnet ef` works with the Api as
  startup project. `UseModuleDatabase<TContext>` is shared with design-time factories.
- `dotnet-ef` 10.0.16 is pinned in `.config/dotnet-tools.json`; `Migrations/` folders are generated code in
  `.editorconfig`.
- `PeriodicJob` runs once at start, then on every tick of a `PeriodicTimer` on `TimeProvider`; a failed run is logged.

## 3. Documentation

- **Status:** Done
- **What:** ADR for dispatching domain events and for startup migrations, ADR-010 update,
  coding standards, testing strategy, BACKLOG (transaction step, integration events and outbox).
- **Commit:** see git log, `docs(docs): record domain event dispatch before save and startup migrations`

## 4. Integration tests

- **Status:** Done
- **What:** `IntegrationTests` with Testcontainers: schema and history table, soft delete filter and
  interceptor, domain event dispatch, startup migration. Unit tests for `PeriodicJob`.
- **Commit:** see git log, `test(kernel): add integration tests for module dbcontext and periodic job tests`
