# Plan

Approved: 2026-12-21

Issue: #18. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **Scope:** the event lifecycle with its creator and the built-in roles. Applications (#22), managing members (#23) and
  custom roles (#24) add their entities and methods to the aggregate later.
- **Permissions are checked by the aggregate:** methods take the id of the acting user (ADR-025).
- **Limits:** name 3–100 characters, optional description up to 10,000.
- **A completed event cannot be cancelled:** USE_CASES contradicted itself and is fixed.

## 1. Events.Domain

- **Status:** Done
- **What:** `Event` (create, edit, publish, cancel, delete, time transitions), `EventActor`, `EventRole`,
  `EventPermissions`, `Schedule`, errors and their codes.

### Notes and decisions

- Error codes of the module live in the domain, not in `Application`: the aggregate returns the errors itself.
- `CanEditInfo` also covers the registration policy; the docs did not say which right does.
- `Edit` replaces all the information at once, as a `PUT` does. In an ongoing event it fails if anything but the
  description differs.
- `Schedule` errors have no `field`: the domain does not know the request JSON. The command in #20 adds it.
- Left for #22: applicants see a private event (`IsVisibleTo`), `Start` and `Cancel` reject pending applications.
- CA1716 is off: `Event` is a keyword in VB, and the backend is C# only.
- `ArchitectureTests` references `Events.Domain` directly until #19 connects the module to the host.

## 2. Tests

- **Status:** Done
- **What:** unit tests of the schedule, creation, lifecycle, editing and access.
