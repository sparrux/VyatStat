# Plan

Approved: 2026-12-19

Each item ends with a stop, a short report and the user's approval; only then it is committed.

## 1. SDK, MSBuild and solution

- **Status:** Pending
- **What:** Add `global.json`, `Directory.Build.props`, `Directory.Packages.props` and an empty
  `VyatStat.slnx` in the repository root. Check that `dotnet --version` in the repository picks
  SDK 10.
- **Commit:** 

### Notes and decisions

- 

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
