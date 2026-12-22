// Regenerates the frontend API client from the endpoints of the backend: Api -> openapi.json -> TypeScript.
// Run it with "pnpm api:generate" in src/frontend. It needs the .NET SDK, but no database and no running API.
import { execFileSync } from 'node:child_process';
import { rmSync } from 'node:fs';
import { join, resolve } from 'node:path';

const generator = import.meta.dirname;
const root = resolve(generator, '../../..');
const api = join(root, 'src/backend/Api');
const frontend = join(root, 'src/frontend');

const run = (command, args, cwd) => execFileSync(command, args, { cwd, stdio: 'inherit' });

// MSBuild skips the document while Api.dll is unchanged, but the endpoints live in the assemblies of the modules
rmSync(join(api, 'obj/Api.OpenApiFiles.cache'), { force: true });

run('dotnet', [
  'build',
  join(api, 'Api.csproj'),
  '-p:OpenApiGenerateDocumentsOnBuild=true',
  `-p:OpenApiDocumentsDirectory=${generator}`,
  '-p:OpenApiGenerateDocumentsOptions=--file-name openapi',
], root);

// The script of the package instead of "pnpm exec": Node.js cannot start pnpm.cmd on Windows without a shell
run(process.execPath, [
  join(frontend, 'node_modules/orval/dist/bin/orval.mjs'),
  '--config',
  join(generator, 'orval.config.mjs'),
], frontend);
