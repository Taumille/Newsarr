# syntax=docker/dockerfile:1.7

# ---------------------------------------------------------------------------
# Frontend (React UI) -> _output/UI
# ---------------------------------------------------------------------------
FROM node:24-slim AS ui

ENV COREPACK_ENABLE_DOWNLOAD_PROMPT=0

WORKDIR /src
COPY . .

RUN corepack enable \
 && yarn install --frozen-lockfile --network-timeout 600000 \
 && yarn build

# ---------------------------------------------------------------------------
# Backend (.NET, self-contained) -> /publish
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:6.0 AS backend

ARG TARGETARCH

WORKDIR /src
COPY . .

# The caches keep downloaded packages (/root/.nuget/packages) and restore
# intermediates (/src/_temp/obj) between builds. With them, NuGet's implicit
# restore during publish is a no-op when the project files and NuGet.Config are
# unchanged, so it never re-contacts the slow Servarr feeds. _temp is in
# .dockerignore, so the obj cache is not shadowed by the COPY above.
RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    --mount=type=cache,target=/src/_temp/obj,sharing=locked \
    set -eux; \
    case "${TARGETARCH}" in \
      amd64) RID=linux-x64 ;; \
      arm64) RID=linux-arm64 ;; \
      *) echo "Unsupported TARGETARCH '${TARGETARCH}'" >&2; exit 1 ;; \
    esac; \
    dotnet publish src/NzbDrone.Console/Sonarr.Console.csproj \
        -c Release -f net6.0 -r "${RID}" --self-contained true \
        -p:SolutionDir=/src/src/ \
        -o /publish; \
    dotnet publish src/NzbDrone.Mono/Sonarr.Mono.csproj \
        -c Release -f net6.0 -r "${RID}" \
        -p:SolutionDir=/src/src/ \
        -o /mono; \
    cd /mono; \
    for f in *; do \
      if [ ! -e "/publish/${f}" ]; then cp -a "${f}" /publish/; fi; \
    done

# ---------------------------------------------------------------------------
# Runtime
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/runtime:6.0 AS runtime

# Sonarr needs libcurl (CurlSharp) and mediainfo at runtime. The dotnet:6.0
# images are Debian 11 (EOL), so apt points at the Debian archive.
RUN rm -f /etc/apt/sources.list.d/* \
 && printf 'deb http://archive.debian.org/debian bullseye main\ndeb http://archive.debian.org/debian-security bullseye-security main\n' > /etc/apt/sources.list \
 && echo 'Acquire::Check-Valid-Until "false";' > /etc/apt/apt.conf.d/99no-check-valid \
 && apt-get update \
 && apt-get install -y --no-install-recommends libcurl4 libsqlite3-0 mediainfo \
 && rm -rf /var/lib/apt/lists/*

WORKDIR /app/bin

COPY --from=backend /publish/ /app/bin/
COPY --from=ui /src/_output/UI/ /app/bin/UI/

# This fork is not served by the Sonarr update feed; disable the built-in updater.
ENV SONARR__UPDATE__MECHANISM=External

RUN ln -sf /app/bin/Sonarr /usr/local/bin/sonarr

VOLUME /config
EXPOSE 8989

ENTRYPOINT ["/app/bin/Sonarr", "-nobrowser", "-data=/config"]
