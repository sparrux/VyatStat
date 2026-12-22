# Plan

Approved: 2026-12-22

Issue: #22. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **A policy changed to `Auto` is for new applications only.** The pending ones still wait for a decision.
- **Closing the registration only stops new applications.** The pending ones can still be approved, rejected or withdrawn.
- **An applicant sees an event that has become private only while the application is pending.** After a rejection or a
  withdrawal the event is hidden.
- **The list of applications with nicknames is part of this task.** It brings the first `Contracts` project,
  `Identity.Contracts`.

## 1. Domain, storage and endpoints

- **Status:** Done
- **What:** opening and closing the registration; submitting, cancelling, approving, rejecting and listing applications;
  `ownRegistration` in the event details.

### Notes and decisions

- Every command loads the whole aggregate with `WithParts()`, which replaces `WithMembers()`: a command may apply a due
  start, and that rejects the pending applications.
- Every change inside the aggregate updates the `events` row, so its `xmin` covers members, roles and applications too
  (ADR-026). The price: of two users who apply at the same instant, one gets `Common.ConcurrentChange`.
- `IUnitOfWork.Save` also turns a violated unique index into `Common.ConcurrentChange`: EF Core may insert the duplicate
  before it checks the version.
- Minimal API reads an enum in the query string only by its C# name. `EnumParameter<TEnum>` in `Kernel.Api` reads the
  camelCase name and puts the names into the OpenAPI document; the lists (#25) will need it too.

## 2. Tests

- **Status:** Done
- **What:** unit tests of the rules, integration tests of concurrent changes and of the start with a pending application,
  functional tests of the endpoints.
