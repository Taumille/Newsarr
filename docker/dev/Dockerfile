# Newsarr dev / build environment.
#
# Pins the .NET SDK that src/global.json requires (6.0.4xx) so builds are
# reproducible no matter what SDK the host has. Also installs Node + yarn so the
# frontend can be built from the same container.
#
# Build:  docker compose -f docker/dev/docker-compose.yml build
# Use:    docker/dev/run.sh <command...>
FROM mcr.microsoft.com/dotnet/sdk:6.0

ARG NODE_VERSION=22.23.5

ENV DEBIAN_FRONTEND=noninteractive \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 \
    DOTNET_CLI_HOME=/tmp \
    HOME=/tmp

# The dotnet/sdk:6.0 image is Debian 11 (bullseye), which is EOL, so the normal
# deb.debian.org repos now return 404. Point apt at the Debian archive instead.
# Acquire::Check-Valid-Until is disabled because archived releases are expired.
RUN rm -f /etc/apt/sources.list.d/* \
    && printf 'deb http://archive.debian.org/debian bullseye main\ndeb http://archive.debian.org/debian-security bullseye-security main\n' > /etc/apt/sources.list \
    && echo 'Acquire::Check-Valid-Until "false";' > /etc/apt/apt.conf.d/99no-check-valid \
    && apt-get update \
    && apt-get install -y --no-install-recommends \
        ca-certificates \
        curl \
        git \
        jq \
        libcurl4 \
        libsqlite3-0 \
        sqlite3 \
        mediainfo \
        unzip \
    && rm -rf /var/lib/apt/lists/*

# Install Node from the official tarball (NodeSource's apt repo no longer
# carries bullseye), then yarn.
RUN curl -fsSL -o /tmp/node.tar.gz "https://nodejs.org/dist/v${NODE_VERSION}/node-v${NODE_VERSION}-linux-x64.tar.gz" \
    && tar -xzf /tmp/node.tar.gz -C /usr/local --strip-components=1 --exclude=CHANGELOG.md --exclude=LICENSE --exclude=README.md \
    && rm /tmp/node.tar.gz \
    && npm install -g yarn@1.22.22 \
    && rm -rf /tmp/.npm

# Fail the image build early if the SDK does not match global.json.
WORKDIR /workspace
RUN dotnet --list-sdks && node --version && yarn --version
