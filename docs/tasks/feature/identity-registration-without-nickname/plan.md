# Plan

Issue: #74. A user registers with a login and a password and gives the nickname on the next page. The behaviour is
described in [USE_CASES](../../../ru/requirements/USE_CASES.md) and [SCREENS](../../../ru/requirements/SCREENS.md).

## Significant decisions

- No nickname is `null`, in the database too. It appears only at the registration: `PUT /api/users/me` still requires
  a nickname, so nobody can remove it.
- Without a nickname only the own account works: `/api/auth/*`, `/api/users/me` and the password change. The user search
  and every endpoint of events answer `403` with `Identity.Nickname.NotGiven`.
- The check is an endpoint filter of the module Identity that the host puts on the endpoints of events, so Events knows
  nothing about it. It reads the database on each request instead of a claim in the cookie: a claim would be stale in
  the other sessions of the user, and the read is one row by the primary key.
- Other modules do not see a user without a nickname: `IUserDirectory` leaves them out, so nobody can add them to an
  event by the id either.
- The pages already work this way on the sample data, only the API client changes.

## 1. Optional nickname, access, migration, API client

- **Status:** Done

## 2. Review, tests, documentation

- **Status:** Done
