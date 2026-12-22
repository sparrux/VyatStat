# Plan

Approved: 2026-12-22

Issue: #23. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **The list of members is part of this task:** without it the client has no member id to remove. Search and sorting
  stay in #25.
- **Everyone who sees the event sees its members.**
- **A member with `CanRemoveActors` can remove anyone except the creator,** other organizers too: roles have no
  hierarchy.
- **A removed user may apply again** like one who left. Blocking them is in the BACKLOG.

## 1. Domain, endpoints and documentation

- **Status:** Done
- **What:** adding a user directly, removing a member, leaving an event, listing the members with nicknames and roles.

### Notes and decisions

- Adding a user with a pending application approves it, so the application does not stay pending forever.
- Members change in a draft, a published and an ongoing event; later `Events.Event.ReadOnly` is returned.
- The user to add is looked up in Identity only after the aggregate has allowed the action.

## 2. Tests

- **Status:** Done
- **What:** unit tests of the rules, integration tests of storage, functional tests of the endpoints.
