# Acceptance

## Acceptance criteria

<!-- Checked when verified. -->

- [ ] `docs/ru/api/conventions.md` covers routes, methods and success codes, JSON format,
      pagination, search and sort, error body, status mapping, hidden resources and
      authentication from the client side, matching the decisions in `task.md`.
- [ ] Every ErrorOr error type has exactly one HTTP status, and the error body has an example
      for a plain error and for a validation error.
- [ ] ADR-021 exists, is listed in `decisions/README.md` and linked from `overview.md`.
- [ ] ADR-012 no longer has an open point about the endpoint wrapper.
- [ ] `docs/ru/development/coding-standards.md` exists, covers the topics in `task.md` and does
      not contradict ADR-002, ADR-009, ADR-010, ADR-011, ADR-016 or `testing-strategy.md`.
- [ ] `.editorconfig` exists, keeps LF line endings consistent with `.gitattributes`, and its C#
      rules match `coding-standards.md`.
- [ ] API versioning is recorded in `BACKLOG.md`.
- [ ] Documentation is in Russian; the task folder is in English; all links resolve.

## Test cases

<!-- Documentation-only task: no automated tests. `.editorconfig` is exercised by the build and
`dotnet format --verify-no-changes` once task #5 adds the solution. -->

| Test | Level | Covers |
|---|---|---|
| Link check of changed Markdown files | Manual | All links resolve |
| Read-through against ADRs and USE_CASES | Manual | No contradictions |

## How to verify

1. Read `docs/ru/api/conventions.md`, ADR-021, ADR-012 and `coding-standards.md`.
2. Check every relative link in the changed files opens an existing file.
3. Open a `.cs` file in an editor that supports `.editorconfig` and check indentation and line
   endings.

## Result

<!-- What was delivered, deviations from the plan, follow-ups (with BACKLOG links), PR link. -->

- **Pull request:** #<number>
