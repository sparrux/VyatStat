# Acceptance

## Acceptance criteria

<!-- Checked when verified. -->

- [x] `dotnet --version` in the repository root prints a 10.0.x SDK.
- [x] `dotnet build VyatStat.slnx` succeeds with 0 warnings and 0 errors.
- [x] All projects target `net10.0` and take shared settings from `Directory.Build.props`;
      no project file contains a package version (central package management).
- [x] The solution contains `AppHost`, `ServiceDefaults` and `Api`
      under `src/backend/`, as in `repository-structure.md`.
- [x] Starting the AppHost opens the Aspire Dashboard with the `api` resource in state Running.
- [x] The dashboard shows structured logs, metrics and traces of the API.
- [x] `GET /health` and `GET /alive` on the API return `200 Healthy`, also with
      `ASPNETCORE_ENVIRONMENT=Production`.
- [x] `dotnet format --verify-no-changes` passes.
- [x] `conventions.md` and `README.md` are updated.
- [x] Banned APIs (`DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`,
      `DateTimeOffset.UtcNow`, `Guid.NewGuid()`) fail the build with RS0030.

## Test cases

<!-- Infrastructure task: no test projects yet, they come in #10. Checks were run by hand. -->

| Test | Level | Covers |
|---|---|---|
| `dotnet --version` inside and outside the repository | Manual | `global.json` pins SDK 10 while SDK 11 is installed |
| `dotnet build VyatStat.slnx --no-incremental`, `dotnet format --verify-no-changes` | Manual | Analyzers and code style pass on all projects |
| `aspire start`, `aspire wait api --status healthy`, dashboard pages | Manual | AppHost runs the API; logs, traces and metrics reach the dashboard |
| `curl /health`, `curl /alive` in Development and Production | Manual | Health endpoints in every environment |
| Temporary file with explicit local type, `this.`, banned calls | Manual | IDE0007, IDE0003 and RS0030 fail the build |

## How to verify

1. `dotnet build VyatStat.slnx`
2. `aspire run` (or `dotnet run --project src/backend/AppHost`), open the dashboard link.
3. `curl -i http://localhost:5168/health` and `curl -i http://localhost:5168/alive`.
4. `ASPNETCORE_ENVIRONMENT=Production dotnet run --project src/backend/Api --no-launch-profile --urls http://localhost:5299`,
   repeat step 3 on port 5299.
5. Add `var now = DateTime.Now;` to any `.cs` file and build: error RS0030.

## Result

<!-- What was delivered, deviations from the plan, follow-ups (with BACKLOG links), PR link. -->

Verified on 2026-12-19:

- SDK: 10.0.302 inside the repository, 11.0.100 outside it.
- Build: 0 warnings, 0 errors; `dotnet format --verify-no-changes` passes.
- `aspire start` from the repository root finds the AppHost; `api` is Running and Healthy.
- Dashboard: structured logs, traces (health probes filtered out) and 34 metric instruments
  (ASP.NET Core, Kestrel, HttpClient, Runtime).
- `/health` and `/alive`: `200 Healthy` in Development and in Production.
- Temporary files: an explicit local type gives IDE0007, `this._value` gives IDE0003, each banned
  call gives RS0030; `Guid.CreateVersion7()` and `TimeProvider.System.GetUtcNow()` build.

Deviations from the plan:

- Projects renamed by the user to `Api`, `AppHost`, `ServiceDefaults` (namespaces `VyatStat.*`);
  `repository-structure.md` and ADR-012 updated.
- `VyatStat.slnx` lists projects without solution folders (user's choice).
- Coding standards changed during the task: local variables always use `var`.
- Item 5 added: banned APIs analyzer, a follow-up of #4.

Follow-ups:

- #7: create `VyatStat.Kernel.Api` with the `ErrorOr → IResult` helper (follow-up of #4, moved
  from #5).
- #8: PostgreSQL resource in the AppHost together with the first DbContext.
- #12: decide whether Caddy exposes `/health` and `/alive`; the API assembly is `Api.dll`.

- **Pull request:** see the PR that closes #5
