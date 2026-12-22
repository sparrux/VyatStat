# Plan

Approved: 2026-12-22

Issue: #24. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **A member acts only within their own rights.** They can give, take away or delete only a role whose rights they all
  have, and switch only the rights they have. Otherwise the right to assign roles would give every other right.
- **Roles change in the same statuses as members:** draft, published and ongoing.
- **Only members see the roles with their rights.** The names of the members' roles stay visible to everyone who sees the
  event.
- **The name of a custom role is unique in the event, ignoring case, 1–50 characters.** Custom roles can be renamed,
  built-in ones cannot.

## 1. Domain, storage and endpoints

- **Status:** Done
- **What:** creating, editing, deleting and listing roles; replacing the roles of a member.

### Notes and decisions

- The roles of a member are replaced as a whole with one `PUT`: a member never stays without a role between two requests.
- The rule about own rights looks only at what changes: an organizer can still give a role to a member who already has
  a stronger one.
- The unique name has no database index: the aggregate checks it, and the version of the event (ADR-026) covers two
  requests at once.
- A deleted role keeps its rows in `event_actor_roles` for the history (ADR-018); a role taken away from a member does not.

## 2. Tests

- **Status:** Done
- **What:** unit tests of the rules, integration tests of storage, functional tests of the endpoints.
