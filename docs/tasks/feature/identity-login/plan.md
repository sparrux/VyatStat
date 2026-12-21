# Plan

Approved: 2026-12-21

Issue: #16. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **One `401` for every failed login:** an unknown login, a wrong password and a lockout all answer
  `Identity.Session.InvalidCredentials`. The frontend may always mention the 30-minute lockout in the text.
- **Current user:** `GET /api/auth/me` returns `id`, `login`, `nickname`, `email`. Login, logout and registration
  answer `204`.
- **Registration signs in** (postponed from #15).

## 1. Session, login, logout, current user

- **Status:** Done
- **What:** `AddIdentityApi()` with the session cookie, `RequireAuthorization()` on the root `/api` group, `Sessions`
  area (`LogInUserCommand`, `LogOutUserCommand`), `GetCurrentUserQuery`, `ICurrentUser` in the Kernel.
- **Commit:** see git log

### Notes and decisions

- For an unknown login and a locked out user the password is hashed anyway: otherwise the response time would tell them
  from a wrong password.
- The endpoints issue the new CSRF token, because it is bound to the user.
- `TwoFactorRememberMe` is registered only because the security stamp check signs out of it.

## 2. Data Protection keys

- **Status:** Done
- **What:** keys in `identity.data_protection_keys`, migration `DataProtectionKeys`.
- **Commit:** see git log

### Notes and decisions

- Migrations moved to `StartingAsync` (ADR-023): Data Protection loads its keys in `StartAsync`, before the table would
  exist on the first run.
- The keys are not encrypted at rest, ASP.NET Core logs a warning about it. ADR-021 describes the consequence.

## 3. Tests

- **Status:** Done
- **What:** FunctionalTests of sessions, lockout, a restarted host and a changed security stamp; the browser client of
  the tests sends the CSRF header like Angular.
- **Commit:** see git log
