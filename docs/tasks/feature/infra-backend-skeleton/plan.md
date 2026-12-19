# Plan

Approved: 2026-12-19

Each item ends with a stop, a short report and the user's approval; only then it is committed.

## 1. SDK, MSBuild and solution

- **Status:** Done
- **What:** Add `global.json`, `Directory.Build.props`, `Directory.Packages.props` and an empty
  `VyatStat.slnx` in the repository root. Check that `dotnet --version` in the repository picks
  SDK 10.
- **Commit:** see git log, `chore(infra): add global.json, msbuild props and solution`

### Notes and decisions

- Files are created with `dotnet new globaljson`, `buildprops`, `packagesprops` and
  `sln --format slnx`, then edited.
- `global.json` sets `allowPrerelease: false`; inside the repository the SDK is 10.0.302, outside
  it the machine default (11.0.100).
- `Directory.Build.props` also sets `Deterministic` and NuGet audit of transitive packages
  (`NuGetAuditMode=all`); with `TreatWarningsAsErrors` a known vulnerability fails the build.
- `Directory.Packages.props` enables `CentralPackageTransitivePinningEnabled`.

## 2. Aspire ServiceDefaults and AppHost

- **Status:** Pending
- **What:** Generate `VyatStat.ServiceDefaults` and `VyatStat.AppHost` with the Aspire 17
  templates (`net10.0`) into `src/backend/`, add them to the solution, move package versions to
  `Directory.Packages.props`, adapt the generated code to the coding standards, map `/health` and
  `/alive` in every environment.
- **Commit:** 

### Notes and decisions

- 

## 3. API host

- **Status:** Pending
- **What:** Generate `VyatStat.Api` with `dotnet new web`, reference ServiceDefaults, call
  `AddServiceDefaults()` and `MapDefaultEndpoints()`, register it in the AppHost. Verify: the
  solution builds without warnings, the AppHost starts, the dashboard shows the API with logs,
  metrics and traces, `/health` and `/alive` answer `Healthy`.
- **Commit:** 

### Notes and decisions

- 

## 4. Documentation

- **Status:** Pending
- **What:** Note on service endpoints `/health` and `/alive` in `docs/ru/api/conventions.md`;
  "Running the backend" section in `README.md` (prerequisites, `aspire run` /
  `dotnet run --project src/backend/VyatStat.AppHost`). Row in `docs/tasks/README.md`.
- **Commit:** 

### Notes and decisions

- 
