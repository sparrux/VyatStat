# Plan

Issue: #33. Sign-in, registration by an invitation link, the page that asks for the name, the section "Профиль" of the
button "A" and the invitation link in the CLI. The pages work on sample data; #68 connects them to the API.

## Significant decisions

- The registration asks only for a login and a password. The nickname is given on `/welcome/say-my-name` and cannot be
  skipped. The backend still requires it on the registration: #74, before #68.
- The guards are already here: a guest goes to the sign-in, a user without a nickname to the page with the name, both
  then return to the page they came for.
- The forms use Signal Forms. The rules of the fields repeat the server ones in `core/auth/user-rules.ts`.
- A refused sign-in is not an error of the form: otherwise the same login and password could not be sent again.
- `vyat-field` always keeps the place of one line under the control, so an error does not move the page.
- `invite-code` prints a link instead of the bare code. The address is the setting `Site:Url`; without it the command
  stops before a new code replaces the old one.

## Sample values

`core/auth/session.ts` lists the values that show the errors: the password `Wrong-1`, the logins `sever.k` (taken) and
`newcomer` (no nickname), the invitation code `wrong`. A reload returns the sample user.

## 1. Pages, profile, CLI

- **Status:** Done

## 2. Review, tests, documentation

- **Status:** Done
