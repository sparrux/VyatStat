# Plan

Approved: 2026-12-20

Issue: #11. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **Layout follows `repository-structure.md`:** `ci.yml` is the entry point (pull requests into `develop` and `master`,
  push to `develop`) and calls the reusable `backend.yml`. `frontend.yml` joins in #28; `code-quality.yml` is in BACKLOG.
- **One required check `Backend / Build and test`** on `develop` and `master`: formatting, Release build with warnings
  as errors, all four test projects (Integration via Testcontainers on the runner's Docker).
- **Admin bypass on `develop`:** `enforce_admins` is turned off there, so small tasks are still pushed directly;
  CI on push to `develop` shows when such a commit breaks something.
- **Branch protection is set through the GitHub API** after the first green run, with the owner's approval.

## 1. Workflows

- **Status:** Done
- **What:** `ci.yml` and `backend.yml`.
- **Commit:** see git log, `ci(ci): build and test the backend on pull requests`

### Notes and decisions

- Actions are pinned to commit SHAs; updates through Dependabot are in BACKLOG.
- xUnit v3 reports failures as GitHub annotations by itself; TRX files are uploaded as an artifact only when the job
  fails.

## 2. Branch protection

- **Status:** Done
- **What:** required check on `develop` and `master`, `enforce_admins` off on `develop`.
- **Commit:** — (repository settings, set through the GitHub API after the first green run of #47)

### Notes and decisions

- The check is bound to the GitHub Actions app, so a status with the same name from elsewhere does not satisfy it.
- "Require branches to be up to date" is off: one developer, rebasing every PR before merge is not worth it.
- Other protection settings are unchanged (conversation resolution on both branches, PR required on `master`).
