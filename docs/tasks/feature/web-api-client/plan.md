# Plan

Approved: 2026-12-22

Issue: #27. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **Orval** generates the client: `HttpClient` services plus `httpResource` functions for reads (ADR-028).
- **The contract and the client are committed**, so the frontend builds without .NET.
- **CI checks that they are up to date** in this task, before the rest of the frontend CI (#28).

## 1. Contract and client generation

- **Status:** Done
- **What:** `tools/generators/api-client`, `pnpm api:generate`, the generated client in `app/src/app/api`.

### Notes and decisions

- The build-time run of the host starts its hosted services, and migrations need a database, so they are removed there.
- The generator deletes MSBuild's cache of the document: it tracks only `Api.dll`, not the assemblies of the modules.

## 2. Tests

- **Status:** Done
- **What:** the CSRF header of a changing request and a repeated read by `httpResource`.

## 3. CI check

- **Status:** Pending
- **What:** a job that generates the client again and fails if it differs from the committed one.
