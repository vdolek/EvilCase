---
paths:
  - "src/Api/**"
  - "src/EvilCase.Host/**"
---

# API and hosting

One process serves everything: `/api/**` is the API,
`/mcp` the MCP server (SDD-023), every other path returns the frontend's `index.html`.

- Rate limiting covers `/api/auth/**`, nothing else. `UseRateLimiter`
  stays after `UseForwardedHeaders` and before `UseAuthentication`.

## API client

Controllers are the single source of truth and DTOs live in `EvilCase.Api.Contract`; the client
is generated from the controller sources. The `EC0xxx` and `EC1xxx` diagnostics are the spec for
both: read the diagnostic, never work around it.

## Secrets and logging

Development additionally loads `src/EvilCase.Host/.env` through DotNetEnv. Three constraints must not change: it runs before
`CreateBuilder`, `NoClobber()`, `TraversePath()`. Set `ASPNETCORE_ENVIRONMENT` in the environment;
`dotnet run --environment` has no effect. Logging and tracing are described in
`deploy/README.md`.
