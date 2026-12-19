# Acceptance

## Acceptance criteria

<!-- Checked when verified. -->

- [x] `docs/ru/api/conventions.md` covers routes, methods and success codes, JSON format,
      pagination, search and sort, error body, status mapping, hidden resources and
      authentication from the client side, matching the decisions in `task.md`.
- [x] Every ErrorOr error type has exactly one HTTP status, and the error body has an example
      for a plain error and for a validation error.
- [x] ADR-021 exists, is listed in `decisions/README.md` and linked from `overview.md`.
- [x] ADR-012 no longer has an open point about the endpoint wrapper.
- [x] `docs/ru/development/coding-standards.md` exists, covers the topics in `task.md` and does
      not contradict ADR-002, ADR-009, ADR-010, ADR-011, ADR-016 or `testing-strategy.md`.
- [x] `.editorconfig` exists, keeps LF line endings consistent with `.gitattributes`, and its C#
      rules match `coding-standards.md`.
- [x] API versioning is recorded in `BACKLOG.md`.
- [x] Documentation is in Russian; the task folder is in English; all links resolve.

## Test cases

<!-- Documentation-only task: no automated tests. `.editorconfig` is exercised by the build and
`dotnet format --verify-no-changes` once task #5 adds the solution. -->

| Test | Level | Covers |
|---|---|---|
| Link check of changed Markdown files | Manual (script) | All relative links and anchors resolve |
| Read-through against ADRs and USE_CASES | Manual | No contradictions |
| Scratch project build with `EnforceCodeStyleInBuild` | Manual | `.editorconfig` C# rules are reported in the build |

## How to verify

1. Read `docs/ru/api/conventions.md`, ADR-021, ADR-012 and `coding-standards.md`.
2. Check every relative link in the changed files opens an existing file.
3. Open a `.cs` file in an editor that supports `.editorconfig` and check indentation and line
   endings.

## Result

<!-- What was delivered, deviations from the plan, follow-ups (with BACKLOG links), PR link. -->

Verified on 2026-12-19:

- Link check: 13 changed Markdown files, all relative links and anchors resolve.
- Each item was reviewed and approved by the user; decisions are recorded in `plan.md`.
- `.editorconfig`: a scratch class library on .NET SDK 11 built with `EnforceCodeStyleInBuild`
  and `GenerateDocumentationFile`. A file following the standards builds clean; a file with
  violations reports IDE0161, IDE0040, IDE1006, IDE0011, IDE0044.

Deviations from the plan:

- New project `VyatStat.Kernel.Api` added to `repository-structure.md` (ADR-012): the
  `ErrorOr → IResult` helper needs ASP.NET Core, which `Kernel.Application` must not reference.
- Rule added on the user's request: default access modifiers are omitted.

Follow-ups:

- #5: create `VyatStat.Kernel.Api`; set `EnforceCodeStyleInBuild=true` and
  `GenerateDocumentationFile=true`; add an analyzer that bans `DateTime.Now`, `DateTime.UtcNow`,
  `DateTimeOffset.Now` and `Guid.NewGuid()`; recheck that IDE0003 (`this.`) is reported in the build.
- #16: error code for a locked-out login without revealing that the login exists.
- API versioning: [BACKLOG](../../../ru/product/BACKLOG.md#версионирование-api).

- **Pull request:** see the PR that closes #4
