# Plan

Approved: 2026-12-20

Issue: #15. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **User is an `IdentityUser<Guid>` in `Identity.Infrastructure`**, no domain aggregate (ADR-024). The data rules are
  validators; limits are constants in `Identity.Domain`. ArchitectureTests allow `Microsoft.AspNetCore.Identity` in
  Infrastructure.
- **CLI is a subcommand of the Api host:** `dotnet Api.dll invite-code generate | show`. Locally an Aspire resource
  `invite-code` with explicit start.
- **The invite code is stored as is**, so `show` can print it again.
- **Email is optional** at registration, not unique, not confirmed.
- **Registration does not sign in:** the session and sign-in after registration come in #16.
- **The deploy stage (#12–#14) moved after A6** in ROADMAP and in the project.

## 1. Module projects and database

- **Status:** Done
- **What:** `Identity.Domain`, `.Application`, `.Infrastructure`, `.Api`; `IdentityModuleDbContext` on
  `IdentityUserContext<User, Guid>`, schema `identity`, migration `InitialIdentity`.
- **Commit:** see git log

### Notes and decisions

- No `Identity.Contracts` yet: it comes with the first module that needs Identity (Events).
- Identity schema version 2: version 3 adds passkeys. The passkey types are ignored explicitly, otherwise the Kernel
  conventions keep the orphaned `IdentityPasskeyData` in the model.
- Identity's own names (`AspNetUsers`, `UserNameIndex`, `fk_..._asp_net_users_...`) are renamed to snake_case.
- Identity's password checks are off: the validator is the one place of the rule, and Identity counts only ASCII
  letters as uppercase.

## 2. Invite code and CLI

- **Status:** Done
- **What:** `RegistrationInvite` aggregate (one row), `GenerateInviteCodeCommand`, `GetInviteCodeQuery`,
  `InviteCodeCli` in the host, Aspire resource.
- **Commit:** see git log

### Notes and decisions

- 32 random bytes in base64url (43 characters); the check is constant-time.
- The CLI prints only the code on stdout and sends logs to stderr; exit codes: 0, 1 (no code yet), 2 (usage).
  The ready link waits for the registration page (BACKLOG, #33).
- The CLI does not migrate the database: the running API has done it.

## 3. Registration endpoint and CSRF

- **Status:** Done
- **What:** `POST /api/auth/register` (`204`), `GET /api/auth/antiforgery`, `AntiforgeryFilter` on the root `/api`
  group, antiforgery options in `AddKernelApi`.
- **Commit:** see git log

### Notes and decisions

- Errors: `400 Common.Validation` with every field error, `403 Identity.Registration.InviteInvalid` for a missing,
  wrong or replaced code, `409 Identity.Login.Taken` (any letter case). The invite is checked first, so nobody without
  a code learns whether a login is taken.
- `RequireAuthorization()` on the root group comes with the cookie scheme in #16.

## 4. Tests

- **Status:** Done
- **What:** unit tests of the invite, the validator and the handler; FunctionalTests on PostgreSQL (Testcontainers,
  a database per host) for registration, CSRF and pending model changes.
- **Commit:** see git log

## 5. Module structure and error codes

- **Status:** Done
- **What:** the owner's folder structure of the module, the model for future modules (`repository-structure.md`,
  ADR-012); every error code in `IdentityErrorCodes`.
- **Commit:** see git log
