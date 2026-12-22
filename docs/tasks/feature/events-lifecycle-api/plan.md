# Plan

Approved: 2026-12-21

Issue: #20. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **`GET /api/events/{eventId}` returns the event and the rights of the current user** in it (`access`). Members with
  nicknames get their own endpoint in #23.
- **Concurrency is checked only through `xmin`** (ADR-026): no version in the API.

## 1. Commands, query and endpoints

- **Status:** Done
- **What:** create, update, publish, cancel, delete and details under `/api/events`; `Events.Api`.

### Notes and decisions

- `IEventRepository.Save` returns `Events.Event.ChangedConcurrently` (409) instead of throwing.
- The validator asks `Schedule.Create` too, so schedule errors come together with those of the other fields.
- Schedule, privacy and registration policy are `[JsonRequired]`: a forgotten privacy must not make an event public.
- `EventQueries.VisibleTo` repeats `Event.IsVisibleTo` in SQL; the lists (#25) will use it too. Both change in #22, when
  applicants start to see private events.
- `access` does not depend on the status: the client combines it with `status`.
- Until #21 the status in the details may lag behind the time; commands apply the due transitions themselves.

## 2. Tests

- **Status:** Done
- **What:** unit tests of the validator, functional tests of the endpoints, integration tests of the conflict and of the
  visibility for a former member.
