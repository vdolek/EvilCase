# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:11.0@sha256:d50f6bd1a60bcc7a16eb0ea542e5663a7ddba5308a35f106c53e5c4465873831 AS sdk

# Everything the restore reads and nothing else. This stage reruns on every source change, but as
# long as no project file changed its output is byte for byte the same, and the cache key of the
# COPY below is computed from that output — which is what keeps the restore cached.
FROM sdk AS projects
COPY src/ /projects/
RUN find /projects -type f \
        ! -name '*.csproj' \
        ! -name 'Directory.*.props' \
        ! -name 'global.json' \
        -delete \
    && find /projects -depth -type d -empty -delete

# The frontend libraries, fonts, compiled modules, stylesheet bundle and app icons the build stage would otherwise generate with its own Node.js.
FROM node:26-alpine@sha256:5f34ae846dc28d3666d2929d94301a3cf79ca946c36f467525ee869dfb171e33 AS libs
WORKDIR /libs
COPY src/App/EvilCase.App/package.json src/App/EvilCase.App/pnpm-lock.yaml src/App/EvilCase.App/pnpm-workspace.yaml src/App/EvilCase.App/build-libs.mjs ./
COPY src/App/EvilCase.App/ts/ ./ts/
RUN npm install --global --no-audit --no-fund "$(node -p 'require("./package.json").packageManager')" \
    && pnpm install --frozen-lockfile \
    && node build-libs.mjs
COPY src/App/EvilCase.App/build-styles.mjs ./
COPY src/App/EvilCase.App/wwwroot/css/ ./wwwroot/css/
RUN node build-styles.mjs
COPY src/App/EvilCase.App/build-icons.mjs ./
COPY src/App/EvilCase.App/wwwroot/favicon.svg src/App/EvilCase.App/wwwroot/manifest.webmanifest ./wwwroot/
RUN node build-icons.mjs

FROM sdk AS build

# The SDK is resolved from the working directory, not from the project, so this has to be the directory
# holding global.json — otherwise the pin is silently ignored and the image builds on whatever SDK the
# base image happens to carry.
WORKDIR /source/src

# The host is published ReadyToRun (EvilCase.Host.csproj) for Alpine and the architecture of the image.
ARG TARGETARCH
COPY --from=projects /projects ./
RUN dotnet restore EvilCase.Host/EvilCase.Host.csproj \
        --os linux-musl \
        --arch ${TARGETARCH}

COPY src/ ./
COPY docs/export/ ../docs/export/
COPY --from=libs /libs/wwwroot/ ./App/EvilCase.App/wwwroot/

ARG VERSION=0.0.0
ARG SOURCE_REVISION=
ARG SOURCE_DATE=
ARG BUILD_DATE=
RUN dotnet publish EvilCase.Host/EvilCase.Host.csproj \
        --configuration Release \
        --os linux-musl \
        --arch ${TARGETARCH} \
        --no-self-contained \
        --no-restore \
        --output /app \
        -p:SkipFrontendLibs=true \
        -p:Version=${VERSION} \
        -p:SourceRevisionId=${SOURCE_REVISION} \
        -p:SourceDate=${SOURCE_DATE} \
        -p:BuildDate=${BUILD_DATE}

FROM mcr.microsoft.com/dotnet/aspnet:11.0-alpine@sha256:2ed709f1f77e0d3fd033bbf28d8b183ad636e0fe7aae11eb6a58c78b5d5ea11c AS final

# ICU: the Alpine image turns globalization off and carries no ICU, which silently makes every
# culture aware comparison ordinal — wrong for Czech data. tzdata: the Alpine image carries no time
# zones, and the host refuses to start without Europe/Prague.
RUN apk add --no-cache icu-data-full icu-libs tzdata
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

WORKDIR /app
COPY --from=build /app .

# The image is published to a public registry and travels without the repository around it
COPY LICENSE.txt .

# The storage root belongs to the image, not to the deployment: a compose file only mounts a volume on
# it. Created before USER so the app user owns it and a fresh named volume inherits that ownership.
ENV EvilBrains__EvilCase__Files__RootPath=/var/lib/evilcase/files
RUN mkdir -p /var/lib/evilcase/files && chown "$APP_UID:$APP_UID" /var/lib/evilcase/files

USER $APP_UID
EXPOSE 8080

# -Y off: BusyBox wget would send the probe through http_proxy and ignores no_proxy.
HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
    CMD wget -Y off --quiet --spider http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "EvilBrains.EvilCase.Host.dll"]
