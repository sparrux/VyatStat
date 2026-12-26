# VyatStat

VyatStat is a web service for running a training group in one place: planning and organizing
events, registering participants and tracking who takes part. Later versions add files and media
attached to events, reports, the group treasury and a knowledge base.

> **Status:** early development. The specification is ready; the first version, `0.1.0`, is in
> progress.

## Roadmap

| Version | Scope |
|---|---|
| `0.1.0` | Events (full lifecycle, registration, participants), users with login and password, base UI library |
| `0.2.0` | File and media storage integrated with events |
| Later | Defined after `0.2.0`; candidates are in the backlog |

Details: [ROADMAP](docs/ru/product/ROADMAP.md), [BACKLOG](docs/ru/product/BACKLOG.md).

## Tech stack

- **Backend:** .NET 10, ASP.NET Core Minimal API, modular monolith, EF Core, PostgreSQL, .NET Aspire
- **Frontend:** Angular, own UI library on Angular CDK, Storybook
- **Infrastructure:** Docker Compose on a single VPS, Caddy, GitHub Actions

## Running the project

Prerequisites:

- .NET SDK 10.0.302 or a later 10.0 feature band (pinned in [`global.json`](global.json));
- Docker, for PostgreSQL;
- Node.js 26 and [pnpm](https://pnpm.io/installation), for the frontend;
- optionally the [Aspire CLI](https://aka.ms/aspire/cli).

Start the Aspire AppHost: it runs the API and the Angular dev server and opens the Aspire Dashboard with logs, metrics and
traces.

```bash
aspire run
```

Without the Aspire CLI:

```bash
dotnet run --project src/backend/AppHost
```

The dashboard link with a login token is printed to the console. The API answers on
`http://localhost:5168`, the web client on `http://localhost:4200`; `GET /health` and `GET /alive` return `Healthy`.

Sign-up needs an invite link: start the `invite-code` resource in the dashboard, the link is in its log. To get made-up
users and events instead, start the `seed` resource once, on an empty database; its log has the login and the password.

Frontend commands are described in [`src/frontend/README.md`](src/frontend/README.md).

Build the backend and check formatting:

```bash
dotnet build VyatStat.slnx
```

```bash
dotnet format VyatStat.slnx --verify-no-changes
```

## Documentation

The specification is written in Russian and lives in [`docs/ru`](docs/ru):

- [Product requirements (PRD)](docs/ru/product/PRD.md)
- [Functional](docs/ru/requirements/FRS.md) and [non-functional](docs/ru/requirements/NFR.md) requirements, [use cases](docs/ru/requirements/USE_CASES.md), [pages](docs/ru/requirements/SCREENS.md)
- [Architecture overview](docs/ru/architecture/overview.md) and [decision records (ADR)](docs/ru/architecture/decisions/README.md)
- [Docker and production setup](docs/ru/deployment/docker.md)
- [C#](docs/ru/development/coding-standards.md) and [frontend](docs/ru/development/frontend-standards.md) coding standards
- [Repository structure](docs/ru/development/repository-structure.md) and [Git workflow](docs/ru/development/git-workflow.md)

## Contributing

The project follows git flow and Conventional Commits; see the [Git workflow](docs/ru/development/git-workflow.md).

## License

[MIT](LICENSE)
