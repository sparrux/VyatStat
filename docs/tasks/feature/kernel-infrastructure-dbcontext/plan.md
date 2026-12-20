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

- **Status:** In progress
- **What:** `Kernel.Infrastructure` project. Base `ModuleDbContext` with schema per module;
  conventions: ignore `AggregateRoot.DomainEvents`, named `SoftDelete` query filter for
  `ISoftDeletable`. Interceptor that turns `Deleted` into a soft delete. `IDomainEventHandler<T>`
  in `Kernel.Application`, registered by `AddHandlers`; dispatch in `SaveChangesAsync`.
- **Commit:**

### Notes and decisions

-

## 2. Registration, startup migrations, background jobs, AppHost

- **Status:** Pending
- **What:** `AddModuleDbContext<TContext>(connectionName, schema)` on the host builder with Aspire
  enrichment; hosted service that migrates each module context at startup; base periodic
  background job (ADR-009); PostgreSQL 18 in the AppHost.
- **Commit:**

### Notes and decisions

-

## 3. Documentation

- **Status:** Pending
- **What:** ADR for dispatching domain events and for startup migrations, ADR-010 update,
  coding standards, repository structure, BACKLOG (transaction step).
- **Commit:**

## 4. Integration tests

- **Status:** Pending
- **What:** `IntegrationTests` with Testcontainers: schema and history table, soft delete filter and
  interceptor, domain event dispatch, startup migration.
- **Commit:**
