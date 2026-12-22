# Plan

Approved: 2026-12-22

Issue: #28. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **One check `Frontend / Build and test`**: formatting, lint, production build, unit tests. It needs no .NET, because
  the API client is committed (ADR-028).
- **Both `Frontend / Build and test` and `API client / Up to date` become required** on `develop` and `master`, next to
  the backend check.
- **Branch protection is set through the GitHub API** after the first green run.

Out of scope: Storybook in CI (#31), E2E tests (#38).

## 1. Workflow

- **Status:** Done
- **What:** `frontend.yml`, called from `ci.yml`.

### Notes and decisions

- There are no path filters: a required check that is skipped by a filter would block the pull request.

## 2. Branch protection

- **Status:** In progress
- **What:** the two required checks on `develop` and `master`.
