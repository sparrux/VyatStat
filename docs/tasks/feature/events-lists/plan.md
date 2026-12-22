# Plan

Approved: 2026-12-22

Issue: #25. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **The common list has every event the user can see, except for drafts,** their own ones too: private events of the
  user and finished or cancelled events are in it.
- **"My events" are two lists,** `involvement=member` and `involvement=applied` of the same endpoint, so search, sorting
  and dates work the same in all of them. Drafts are in the first one.
- **Only pending applications count as applied:** after an approval the event moves to the list of the member, after
  a rejection it leaves the list.
- **Search and sorting of members are postponed** to the BACKLOG: nicknames live in Identity, and the paged list from #23
  is enough for a small group.

## 1. List endpoint, search index and documentation

- **Status:** Done
- **What:** `GET /api/events` with paging, search, sorting, a period and involvement; a trigram index on the name.

### Notes and decisions

- By default the latest start comes first.
- The period is half-open like the event itself: an event that ends exactly at `from` or starts exactly at `to` is not
  in the list.
- `Events.Application` references the Npgsql provider: `ILike` exists only there (noted in ADR-027).
- The extension is declared without a schema: the EF snapshot loses `public`, and the host would refuse to start
  because of "pending model changes". PostgreSQL puts it into `public` anyway.

## 2. Tests

- **Status:** Done
- **What:** unit tests of the validator, integration tests of the index, functional tests of the endpoint.
