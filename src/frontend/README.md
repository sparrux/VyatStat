# VyatStat frontend

Angular workspace with two projects: the application (`projects/app`) and the UI library `@vyat/ui` (`projects/ui`).
The structure and dependency rules are in the [architecture overview](../../docs/ru/architecture/overview.md), the code
style is in the [frontend standards](../../docs/ru/development/frontend-standards.md).

Requires Node.js 26 and pnpm. The usual way to run everything is `aspire run` from the repository root: it installs the
packages and starts the database, the API and this dev server on `http://localhost:4200`.

| Command             | What it does                                                                    |
| ------------------- | ------------------------------------------------------------------------------- |
| `pnpm install`      | Installs the packages                                                           |
| `pnpm start`        | Dev server only; `/api` goes to the API started with its `https` launch profile |
| `pnpm lint`         | ESLint, including the layer boundaries, and Stylelint                           |
| `pnpm test`         | Unit tests (Vitest), the tests of the layer boundaries and of the themes        |
| `pnpm build`        | Production build of the application and the library into `dist/`                |
| `pnpm storybook`    | Storybook, the catalog of the interface, on `http://localhost:6006`             |
| `pnpm test:stories` | Stories in both themes: rendering, behaviour, accessibility; needs Chromium     |
| `pnpm format`       | Formats the code with Prettier                                                  |
| `pnpm format:check` | Checks the formatting                                                           |
| `pnpm api:generate` | Regenerates the API client from the backend endpoints; needs the .NET SDK       |

`pnpm test:stories` runs in CI. To run it locally, install the browser once: `pnpm exec playwright install --only-shell
chromium`.

`projects/app/src/app/api` is generated: after a change of the API run `pnpm api:generate` and commit the result.

The API issues only `Secure` cookies. Chrome and Firefox accept them on `http://localhost`, Safari does not: use another
browser for development.
