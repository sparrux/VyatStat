# Acceptance

## Acceptance criteria

<!-- Checked when verified. -->

- [ ] `dotnet --version` in the repository root prints a 10.0.x SDK.
- [ ] `dotnet build VyatStat.slnx` succeeds with 0 warnings and 0 errors.
- [ ] All projects target `net10.0` and take shared settings from `Directory.Build.props`;
      no project file contains a package version (central package management).
- [ ] The solution contains `VyatStat.AppHost`, `VyatStat.ServiceDefaults` and `VyatStat.Api`
      under `src/backend/`, as in `repository-structure.md`.
- [ ] Starting the AppHost opens the Aspire Dashboard with the `api` resource in state Running.
- [ ] The dashboard shows structured logs, metrics and traces of the API.
- [ ] `GET /health` and `GET /alive` on the API return `200 Healthy`, also with
      `ASPNETCORE_ENVIRONMENT=Production`.
- [ ] `dotnet format --verify-no-changes` passes.
- [ ] `conventions.md` and `README.md` are updated.

## Test cases

<!-- Filled in step 4. C# names: <Condition>_<Action>_<Result>. -->

| Test | Level | Covers |
|---|---|---|
|  |  |  |

## How to verify

1. `dotnet build VyatStat.slnx`
2. `aspire run` (or `dotnet run --project src/backend/VyatStat.AppHost`), open the dashboard link.
3. `curl -i <api url>/health` and `curl -i <api url>/alive`.
4. `ASPNETCORE_ENVIRONMENT=Production dotnet run --project src/backend/VyatStat.Api`, repeat step 3.

## Result

<!-- What was delivered, deviations from the plan, follow-ups (with BACKLOG links), PR link. -->

- **Pull request:** #<number>
