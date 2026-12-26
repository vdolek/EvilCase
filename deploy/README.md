# Deployment

The application runs as a single container image published to `ghcr.io/vdolek/evilcase`.

## Image

Built from the repository root `Dockerfile`; the build context is the root and the solution lives in `src/`. `.dockerignore` excludes everything outside `src/` except `LICENSE.txt`.

- `node:22-alpine` runs `build-libs.mjs`, `build-styles.mjs` and `build-icons.mjs`: the frontend libraries, fonts, the modules compiled from `src/App/EvilCase.App/ts`, the stylesheet bundle and the app icons, into `wwwroot`. It checks no types; CI's build does.
- `sdk:11.0` restores and publishes `EvilCase.Host` with `SkipFrontendLibs=true`, taking `wwwroot` from the Node stage. The Blazor WebAssembly bundle comes with it.
- `aspnet:11.0-alpine` runs it as the image's non-root user on port 8080. Entry point `EvilBrains.EvilCase.Host.dll` — `src/Directory.Build.props` renames the assembly.
- `HEALTHCHECK` calls `/health/live` through `curl`.
- `tzdata` carries `Europe/Prague`, the zone of the times in a file archive; the host does not start without it.
- The storage root for uploaded files, `/var/lib/evilcase/files`, is created for the image's user and is fixed there.

## Registry tags

`.github/workflows/Docker.yml` calls `CI.yml` as a reusable workflow and only builds if it passes, so nothing is published from a commit that fails lint, build or tests.

After it publishes an image from `master` or a release, `.github/workflows/docker-home.yml` starts the `update-app` workflow in `docker-home`, which deploys `edge` to staging and a release to production. It needs the secret `DOCKER_HOME_TOKEN`, a fine-grained token with *Actions: Read and write* on `docker-home` only; when it is missing or expired, the workflow fails and nothing deploys the image until `Update docker-home` is run by hand with `edge` or the released version.

| Trigger | Tags |
| --- | --- |
| Push to `master` | `edge`, `master-<sha>` |
| Published release `v1.2.3` | `1.2.3`, `1.2`, `1`, `latest` |
| Published prerelease | the version only, never `latest` |
| Manual run from another branch | the branch name |

The manual-run rule exists so such a run matches at least one tag: an empty tag list pushes nothing and leaves the provenance attestation without a digest to sign.

The release tag also becomes the assembly version, through the `VERSION` build argument; any other published build is `<last release>-edge.<commits since>`. `SOURCE_REVISION` and `SOURCE_DATE` carry the commit and its date, `BUILD_DATE` the date of the build. A build without the arguments is `0.0.0`. `GET /version` answers with all four, to anyone. No MinVer or GitVersion — `.git` is not in the build context.

The provenance statement is stored on GitHub, not in the registry. Verify with `gh attestation verify oci://ghcr.io/vdolek/evilcase --repo <owner>/<repo>`.

## Hosting keys

Three keys under `EvilBrains:EvilCase:Hosting` adapt the pipeline to what sits in front of it:

- `BehindReverseProxy` (default `false`) calls `UseForwardedHeaders` first, with `KnownProxies` cleared, `KnownIPNetworks` set to `KnownProxyNetworks` and `ForwardLimit = 1`. Without `KnownProxyNetworks` the single trusted hop is the whole defence: a deployment that turns it on must not be reachable except through that proxy.
- `KnownProxyNetworks` (default empty) lists CIDR ranges, such as `10.244.0.0/16`. With `BehindReverseProxy` on, forwarded headers are honoured only from an address in them. As environment variables its entries are `EvilBrains__EvilCase__Hosting__KnownProxyNetworks__0`, `__1` and so on; a single value without an index stops the host at startup, as does a malformed range. Behind a cluster ingress it is the range the proxy connects from. A wrong range makes the application see the proxy as the client: all users share one sign-in rate-limit partition and every request looks like plain HTTP.
- `HttpsRedirection` (default `true`) turns `UseHttpsRedirection` off where something in front already redirects. `/health/*` is excluded from redirection either way.

The one-time file links the MCP server hands out are absolute URLs built from the scheme and host of the `/mcp` request. `AllowedHosts` (top-level key) lists the hosts the application answers to; production sets it to the public host plus `localhost`, which the container health check calls. Behind a proxy, `BehindReverseProxy` supplies the scheme from `X-Forwarded-Proto`; the host is the `Host` header, so the proxy forwards the original one.

## Several replicas

- Startup and liveness probes call `/health/live`, readiness `/health/ready`. A probe sends `Host: localhost` or another host in `AllowedHosts`; host filtering answers any other with 400.
- `/health/live` answers only after the startup migrations finish, so the startup probe allows the slowest migration.
- EF Core holds a database lock while migrating; replicas starting together wait for each other.
- The first administrator seed runs against an empty database with one replica.
- Uploaded files need storage all replicas share, such as a `ReadWriteMany` volume, at `/var/lib/evilcase/files`.
- Rate limits count per replica.

## Outbound network

Verifying the seal of an ISDS data message or a signature in a PDF, P7M or P7S file asks the
issuers for the revocation status of the signing certificate and the intermediates above it: OCSP
and CRL over plain HTTP at the URLs the certificates name, with a 10 s timeout per request. The
bundled certificates name these hosts:

- PostSignum: `ocsp.postsignum.cz`, `crl.postsignum.cz`, `crl2.postsignum.cz`, `crl.postsignum.eu`;
  the retired hierarchy `www.postsignum.cz`, `www2.postsignum.cz`, `postsignum.ttc.cz`.
- I.CA: `ocsp.ica.cz`, `qcrldp1.ica.cz`, `qcrldp2.ica.cz`, `qcrldp3.ica.cz`.
- eIdentity: `ocsp.eidentity.cz`, `www.acaeid.cz`, `pub1.acaeid.cz`, `pub2.acaeid.cz`.

Without that egress every such signature reads as unverifiable.

## Telemetry

Logs go to the console always: JSON outside `Development`. Logs and traces are exported over OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set; every exporter setting comes from the standard `OTEL_*` variables. Requests to `/api/**` and `/mcp` are traced and logged one entry each; the signature check after an upload is traced from its start. The service name is `evilcase`; `deployment.environment.name` of every exported log and trace carries the ASP.NET Core environment and `host.name` the container or pod; the console prints the environment once, at start. The browser logs to its own console only.

For Seq:

```
OTEL_EXPORTER_OTLP_ENDPOINT=https://<seq>/ingest/otlp
OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf
OTEL_EXPORTER_OTLP_HEADERS=X-Seq-ApiKey=<key>
```

## Compose stack

`docker-compose.yml` runs the application; `.env` next to it (gitignored, `.env.example` documents the keys) holds the variables.

The database is not part of the stack — `EVILCASE_CONNECTION_STRING` points at an existing PostgreSQL, version 18 or later. The schema is migrated on startup unless `EvilBrains__EvilCase__Database__MigrateOnStartup=false` is added to the service environment; a separate rollout applies the idempotent `database.sql` artifact CI publishes. The role in the connection string must be able to `CREATE EXTENSION`, for `unaccent` and `pg_trgm`, and `CREATE SCHEMA`, for the `history` schema.

The service is published over plain HTTP for a reverse proxy that terminates TLS, so it sets `BehindReverseProxy=true` and `HttpsRedirection=false`. `EVILCASE_HOST` is the public host name; the stack sets `AllowedHosts` to it and `localhost`. The port is published on every interface (`EVILCASE_PORT` picks the host port) for a proxy on another machine. `EVILCASE_PROXY_NETWORK` (required) is the single `KnownProxyNetworks` entry: the range the proxy connects from, such as its address with `/32`. Forwarded headers from any other address are ignored. A wrong range makes the application see the proxy as the client: all users share one sign-in rate-limit partition and no response carries `Strict-Transport-Security`. The proxy redirects HTTP to HTTPS, forwards the original `Host` and sends `X-Forwarded-For` and `X-Forwarded-Proto`. It accepts a request body of 151 MB, the 150 MB upload limit with its multipart envelope, such as nginx's `client_max_body_size 151m`. Everything that reaches the port reaches the service over plain HTTP; Docker's published ports bypass `ufw` and `firewalld`, so only a `DOCKER-USER` rule limits them to the proxy.

`EVILCASE_ENVIRONMENT` is the ASP.NET Core environment, `Production` unless set; a staging stack sets `Staging` and, on the Docker host of another stack, a `COMPOSE_PROJECT_NAME` of its own such as `evilcase-staging`, without which it replaces that stack, which behaves as `Production` and shows its name in the top bar. `Development` is for local runs only: it maps Scalar and lets EF Core log sensitive data.

The `OTEL_EXPORTER_OTLP_*` variables pass through to the container.

File bytes live on the `files` named volume, mounted at `/var/lib/evilcase/files`; the path is fixed in the image, and nothing in `.env` configures it. Without the mount, the files die with the container. A file's bytes are never deleted, so the volume only grows.

```
cp .env.example .env   # then fill in the proxy range, the connection string and the JWT key
docker compose up -d
```

## Local application stack

`docker-compose.local.yml` (project name `evilcase-local`) is the deployed stack's development
twin: it builds the image from the repository instead of pulling it, and runs its own PostgreSQL
next to it. `dotnet r run-docker` from `src/` is the whole command — no `.env`, no dev
certificate, no database of one's own.

It is there for a person who wants the application running without setting anything up. Verifying
a change is the run-app skill, which says nothing of this stack on purpose: one address, one
database and one image build per change are not what a validation needs.

```
docker compose -f deploy/docker-compose.local.yml up --build
```

The application answers on `http://localhost:8080` (`EVILCASE_PORT` picks another host port, and
`deploy/.env` of the stack above is read here too) and seeds `admin@evilcase.local` /
`DevPassword123!`. Plain HTTP with nothing in front, so `HttpsRedirection` is off and
`BehindReverseProxy` stays at its default.

The image is the deployed one, the configuration is not: it runs as `Development`, which maps
Scalar at `/scalar` and lets EF Core log sensitive data. `EVILCASE_PORT` is the only variable it
takes from that `.env` — the `OTEL_*` variables do not reach it, so it logs to the console only.

The database publishes no port: the application reaches it over the compose network, and
publishing would collide with the development stack below. Like it, it is throwaway — constant
credentials, and its data directory is a `tmpfs`, so it lives in RAM and dies with the container.

## Local development database

`docker-compose.dev.yml` is a separate stack (project name `evilcase-dev`) that runs PostgreSQL only, on `127.0.0.1:5432` with the credentials `.env.example` of the host already points at. It is for development, never for a deployment: the password is a constant and the data directory is a `tmpfs`, so the data lives in RAM, `down` wipes it and the next start migrates and seeds an empty database again.

```
docker compose -f deploy/docker-compose.dev.yml up -d --wait
```

`--wait` returns once the health check passes, so the host cannot start ahead of it.
