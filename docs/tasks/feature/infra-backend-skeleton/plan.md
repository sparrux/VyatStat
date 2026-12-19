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

- **Status:** Done
- **What:** Generate `VyatStat.ServiceDefaults` and `VyatStat.AppHost` with the Aspire 17
  templates (`net10.0`) into `src/backend/`, add them to the solution, move package versions to
  `Directory.Packages.props`, adapt the generated code to the coding standards, map `/health` and
  `/alive` in every environment.
- **Commit:** see git log, `chore(infra): add aspire service defaults and apphost`

### Notes and decisions

- Installed templates are Aspire 17.0.0; packages are set to the latest stable versions: Aspire
  17.0.2, OpenTelemetry 1.22.0. `Microsoft.Extensions.Http.Resilience` and `ServiceDiscovery`
  stay on 10.11.1 (11.x belongs to .NET 11).
- ServiceDefaults namespace is `VyatStat.ServiceDefaults` instead of the template's
  `Microsoft.Extensions.Hosting` (IDE0130: namespace matches the folder); hosts add a `using`.
- Health endpoints are mapped in every environment and return only the status. Template comments
  and commented-out code (Azure Monitor, gRPC) are removed, redundant `private` dropped.
- `Directory.Build.props`: `GenerateDocumentationFile=true`, needed for IDE0005 on build;
  `CS1591` is suppressed because XML docs are required only for Kernel and `*.Contracts`.
- Template files came with CRLF and were converted to LF.
- Coding standards change requested during the item: local variables always use `var`
  (`.editorconfig`: IDE0007 is a warning, IDE0008 off; `coding-standards.md` updated). Committed
  separately as `docs(docs): require var for local variables`.

## 3. API host

- **Status:** Done
- **What:** Generate `VyatStat.Api` with `dotnet new web`, reference ServiceDefaults, call
  `AddServiceDefaults()` and `MapDefaultEndpoints()`, register it in the AppHost. Verify: the
  solution builds without warnings, the AppHost starts, the dashboard shows the API with logs,
  metrics and traces, `/health` and `/alive` answer `Healthy`.
- **Commit:** see git log, `chore(infra): add api host and run it from the apphost`

### Notes and decisions

- The AppHost uses `AddDotnetProject("api", "../Api/Api.csproj")` from `Aspire.Hosting.Dotnet`
  (Aspire 17), so it needs no project reference to the API; `WithHttpHealthCheck("/health")`
  makes the dashboard wait for readiness.
- The API launch profile does not open a browser: the host has no page at `/`.
- Projects renamed by the user: folders and project files are `src/backend/Api/Api.csproj`,
  `AppHost/AppHost.csproj`, `ServiceDefaults/ServiceDefaults.csproj`; namespaces stay
  `VyatStat.*` through `RootNamespace`. `aspire.config.json` now points to `AppHost.csproj`.
- `VyatStat.slnx` lists projects by `Project Path` only, without solution folders (user's choice).
- Verified: `aspire start` shows `api` Running and Healthy; logs, traces (health probes filtered
  out) and metrics (ASP.NET Core, Kestrel, HttpClient, Runtime) reach the dashboard; `/health` and
  `/alive` return `200 Healthy` in Development and Production.

## 4. Documentation

- **Status:** Done
- **What:** Note on service endpoints `/health` and `/alive` in `docs/ru/api/conventions.md`;
  "Running the backend" section in `README.md` (prerequisites, `aspire run` /
  `dotnet run --project src/backend/AppHost`). Row in `docs/tasks/README.md`.
- **Commit:** see git log, `docs(docs): describe service endpoints and running the backend`

### Notes and decisions

- `conventions.md`: new subsection "Служебные эндпоинты" under routes; the `/api` rule names them
  as the exception. Whether Caddy exposes them is left to #12.
- `README.md`: status updated to "0.1.0 in progress"; "Running the backend" lists prerequisites,
  `aspire run`, `dotnet run --project src/backend/AppHost`, build and format commands.
- The task index row in `docs/tasks/README.md` was added with the spec commit.
- Verified: `aspire start` from the repository root finds the AppHost; `dotnet run --project
  src/backend/AppHost` prints the dashboard link; `/health` answers `Healthy` in both cases.

## 5. Banned APIs analyzer

- **Status:** Done
- **What:** Added after item 4 (follow-up of #4 assigned to #5). Enable
  `Microsoft.CodeAnalysis.BannedApiAnalyzers` for every project through `Directory.Packages.props`
  and a root `BannedSymbols.txt`: current time only through `TimeProvider` (ADR-009), ids only
  through `Guid.CreateVersion7()` (ADR-002). A banned call fails the build.
- **Commit:** see git log, `chore(infra): ban current time and guid apis`

### Notes and decisions

- `Microsoft.CodeAnalysis.BannedApiAnalyzers` 5.6.0 is a `GlobalPackageReference` in
  `Directory.Packages.props`, so every project gets it without a `PackageReference`;
  `Directory.Build.props` adds the root `BannedSymbols.txt` as `AdditionalFiles`.
- Banned: `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`,
  `DateTimeOffset.UtcNow`, `Guid.NewGuid()`. `DateTime.Today` and `DateTimeOffset.UtcNow` are
  added beyond the list in `coding-standards.md`, which is updated to match.
- `Guid.CreateVersion7()` stays allowed as in ADR-002.
- Verified with a temporary file: each banned call is a build error RS0030 with the hint from
  `BannedSymbols.txt`; `Guid.CreateVersion7()` and `TimeProvider.System.GetUtcNow()` build.
- Also rechecked the #4 follow-up: IDE0003 (`this.`) is reported in the build.
