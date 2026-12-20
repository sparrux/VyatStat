# Plan

Approved: 2026-12-20

Issue: #9. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **OpenAPI and Scalar only in Development.** `/openapi/v1.json` and `/scalar` are not mapped in other
  environments. This changes "На VPS работает API со Scalar" in ROADMAP stage A1.
- **Build-time generation of the document is left to #27** (frontend API client).
- **Error responses are described in the contract**: our `ProblemDetails` shape (`code`, `params`,
  `errors[]`) is a schema of its own, so the generated client gets typed errors.

## 1. OpenAPI document, enums as strings, error schema

- **Status:** Done
- **What:** `AddOpenApi` in `Kernel.Api` `AddKernelApi()`; JSON enums as camelCase strings (from #7);
  a transformer that adds the error response schema to every operation.
- **Commit:** see git log, `feat(api): add openapi document and scalar ui`

### Notes and decisions

- `ProblemHttpResult` brings no response metadata, and which error statuses an endpoint returns depends on the
  handler, so every operation gets one `default` response with the `ErrorResponse` schema. `ErrorResponse` is a
  contract-only type; only `type`, `title`, `status`, `code`, `traceId` are required.
- Enums and `DateTimeOffset` (custom converter) got no `"type"` in the schema: a schema transformer sets `string`.
- JSON number handling is strict: the web defaults also read numbers from strings, and every integer in the
  contract became `integer | string`. Numeric enum values are refused on input too.

## 2. OpenAPI and Scalar endpoints in the host

- **Status:** Done
- **What:** `MapOpenApi()` and `MapScalarApiReference()` in `Api` in Development; a Scalar link on the `api`
  resource in the Aspire dashboard.
- **Commit:** see git log, `feat(api): add openapi document and scalar ui`

### Notes and decisions

- Health endpoints are not in the document (checked by running the host).
