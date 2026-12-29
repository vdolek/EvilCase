# EvilCase

A case-file system for administrative and legal proceedings.

.NET 11, PostgreSQL, deployment secrets from environment variables. `src/global.json` pins the SDK;
`.claude/hooks/session-start.sh` takes the image tag from it.
Node.js 26+ and pnpm are build prerequisites: the App build runs `pnpm install` and generates the gitignored `wwwroot/lib`, `wwwroot/fonts`, `wwwroot/js` (compiled from `ts/`) and `wwwroot/icons`.

## Solution map

All code lives in `src/` (solution `EvilCase.slnx`). `EvilCase.Host` is the only runnable
project: one process serves `/api/**`, the MCP server at `/mcp` (SDD-023) and the frontend on
every other path. `Api/EvilCase.Api` is the API as a library, `Api.Client` the typed client
`Api.Client.Generator` generates from the controllers, `Api.Contract` the shared DTOs.
`App/EvilCase.App` is the Blazor WebAssembly frontend. `Business/EvilCase.Business` holds the
business logic, `Business/EvilCase.Domain` the dependency-free shared kernel, `Common/EvilCase.Auth`
authentication, `Common/EvilCase.Files` file storage on disk, `Common/EvilCase.Ai` the way to the AI
provider, `Common/EvilCase.Analyzers` the code analyzers. `Data/EvilCase.Data` is the EF Core model
(PostgreSQL) and the way to the database; `Data.Migrations` its migrations. `Tests/EvilCase.Tests`
holds the tests (NUnit).

The rules are in `.claude/rules/` and load themselves — always, or when a file in their area is
read. Detail sits next to what it describes: `docs/sdd/`, `docs/adr/`, `deploy/README.md` and the
`run-app` skill.

## Project rules

- `/security-review` (`github.md`) also covers authentication, tenant isolation and file storage.
- Real data that must never appear here: case content, names, file marks. Real case folders on the
  owner's disk are read-only reference.
- Code that falsifies an SDD beyond the change at hand is a question to the owner.
- A pwsh script sets `Set-StrictMode` and `$ErrorActionPreference`.
- A question to the owner goes to the conversation, never a GitHub issue, each its own message with a
  `PushNotification`.
- `add` and `commit` go in one call.

## Commands

Run everything from `src/`; `r` is a local tool, `dotnet tool restore` once per clone.

- `dotnet r build` — build solution (Release, warnings as errors)
- `dotnet r test` — run tests; iterate with `dotnet r test -- --no-build --filter FullyQualifiedName~<type>`
- `dotnet r format` / `format-check` — format / verify formatting
- `dotnet r app-verify` — frontend install, format check, lint and type check
- `dotnet r ai-check` — verify the AI instruction length limits
- `dotnet r e2e` — Playwright tests against the published host; needs the dev PostgreSQL
- `dotnet r ci` — every check above
- `dotnet r run` — run at `https://localhost:5000` (Scalar at `/scalar` in dev); needs a reachable PostgreSQL and a seeded administrator — `README.md` has both
- `dotnet r run-docker` — the same in Docker with its own PostgreSQL
- `dotnet r add-migration` / `remove-migration` / `generate-sql-script` — EF migrations

In `App/EvilCase.App`: `pnpm lint` and `pnpm verify` run one check of the frontend, `pnpm format`
formats the TypeScript, `pnpm screenshots <url> <out-dir> <name>=<path>…` takes the screenshots of a
pull request.
