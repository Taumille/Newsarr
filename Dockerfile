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
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend

ARG TARGETARCH

WORKDIR /src
COPY . .

RUN set -eux; \
    case "${TARGETARCH}" in \
      amd64) RID=linux-x64 ;; \
      arm64) RID=linux-arm64 ;; \
      *) echo "Unsupported TARGETARCH '${TARGETARCH}'" >&2; exit 1 ;; \
    esac; \
    dotnet publish src/NzbDrone.Console/Newsarr.Console.csproj \
        -c Release -f net10.0 -r "${RID}" --self-contained true \
        -p:NuGetAudit=false -p:SolutionDir=/src/src/ \
        -o /publish; \
    dotnet publish src/NzbDrone.Mono/Newsarr.Mono.csproj \
        -c Release -f net10.0 -r "${RID}" \
        -p:NuGetAudit=false -p:SolutionDir=/src/src/ \
        -o /mono; \
    cd /mono; \
    for f in *; do \
      if [ ! -e "/publish/${f}" ]; then cp -a "${f}" /publish/; fi; \
    done

# ---------------------------------------------------------------------------
# Runtime
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime

WORKDIR /app/bin

COPY --from=backend /publish/ /app/bin/
COPY --from=ui /src/_output/UI/ /app/bin/UI/

# This fork is not served by the Sonarr update feed; disable the built-in updater.
ENV NEWSARR__UPDATE__MECHANISM=External

RUN ln -sf /app/bin/Newsarr /usr/local/bin/newsarr

VOLUME /config
EXPOSE 8989

ENTRYPOINT ["/app/bin/Newsarr", "-nobrowser", "-data=/config"]
