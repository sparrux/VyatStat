# Acceptance

## Acceptance criteria

<!-- Checked when verified. -->

- [ ] `dotnet build VyatStat.slnx` passes with zero warnings; `dotnet format` reports no changes.
- [ ] `Kernel.Application` does not reference ASP.NET Core; `Kernel.Api` is the only Kernel
      project that does.
- [ ] A handler resolved from DI is wrapped: logging outside, validation inside.
- [ ] A request with validation failures does not reach the handler and returns all failures as
      `Error.Validation` with the rule's code, `field` in camelCase and params without the
      property value.
- [ ] Logging writes `Information` on success, `Warning` with codes on errors, `Error` on an
      exception, and never the request contents.
- [ ] `ToProblem()` gives the status and body from the API conventions for every error type,
      including the `400` validation body.
- [ ] Every error response has `code` and `traceId`; an unknown route gives `404` with
      `Common.NotFound`.
- [ ] An unhandled exception gives `500` with `Common.Unexpected` and no details outside
      Development.
- [ ] ADR-010 describes the pipeline.
- [ ] Unit tests pass.

## Test cases

<!-- Filled in step 4. C# names: <Condition>_<Action>_<Result>. -->

| Test | Level | Covers |
|---|---|---|
|  |  |  |

## How to verify

1. 

## Result

<!-- What was delivered, deviations from the plan, follow-ups (with BACKLOG links), PR link. -->

- **Pull request:** #<number>
