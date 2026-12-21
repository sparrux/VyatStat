# Plan

Approved: 2026-12-21

Issue: #17. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **Routes:** the profile and the search live under `/api/users`; `GET /api/auth/me` moves to `GET /api/users/me`, as
  the API conventions say. `/api/auth` keeps login, logout, registration and the CSRF token.
- **Wrong current password** counts as a failed login: five in a row lock the user out of both the login and the
  password change for 30 minutes. The current session keeps working.
- **Search returns only `id` and `nickname`:** the login stays private, so users with the same nickname look the same.
- **Empty search** returns every user, page by page.

## 1. Nickname

- **Status:** Done
- **What:** `PUT /api/users/me`, the nickname and password rules shared with the registration.

## 2. Password

- **Status:** Done
- **What:** `POST /api/users/me/change-password`; other sessions end within a minute (ADR-021), the current one stays.

### Notes and decisions

- A wrong current password is a `400` validation error of the `currentPassword` field (`Identity.Password.CurrentInvalid`),
  not a `401`: the session is valid, and the form shows the error next to the field. A lockout gives the same error.

## 3. User search

- **Status:** Done
- **What:** `GET /api/users`, shared pagination and search pattern in the Kernel (the event lists will use them too).

## 4. Tests

- **Status:** Done
