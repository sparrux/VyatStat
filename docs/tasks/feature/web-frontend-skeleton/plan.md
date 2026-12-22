# Plan

Approved: 2026-12-22

Issue: #26. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **The application uses `@vyat/ui` from source** through a path alias; the library build only checks that it stands alone.
- **`aspire run` starts the frontend too**, and the dev server proxies `/api` to the API.
- **TypeScript tests** are `describe` plus a plain phrase in `it`.

Out of scope: API client (#27), frontend CI (#28), tokens and the style linter (#30), Storybook and components (#31).

## 1. Workspace, linters, Aspire and documentation

- **Status:** Done
- **What:** Angular 22 workspace with `app` and `ui`, ESLint with layer boundaries, Prettier, Vitest, the `web` resource
  in the AppHost, `docs/ru/development/frontend-standards.md`.

### Notes and decisions

- TypeScript stays on 6.0: Angular 22 does not support 7.
- Boundaries are an allowlist: an import that no rule allows is an error, so a new folder needs a rule.
- The proxy targets the HTTPS address of the API: it issues only `Secure` cookies and answers 500 over plain HTTP.
- `ng test ui` fails while the library has no tests, so `pnpm test` skips it; #31 adds it with the first component.

## 2. Tests

- **Status:** Done
- **What:** the application shell and the layer boundaries.
