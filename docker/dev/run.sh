#!/usr/bin/env bash
# Run a command inside the Newsarr dev/build container with the repo mounted.
#
# Examples:
#   docker/dev/run.sh dotnet --info
#   docker/dev/run.sh dotnet build src/Sonarr.sln -c Debug
#   docker/dev/run.sh dotnet test src/NzbDrone.Core.Test/Sonarr.Core.Test.csproj -c Debug
#   docker/dev/run.sh bash
set -euo pipefail

cd "$(dirname "$0")"

export HOST_UID="$(id -u)"
export HOST_GID="$(id -g)"

# Bind-mounted NuGet cache so restores are fast and files stay host-owned.
mkdir -p "../../.docker-cache/nuget"

docker compose build build
exec docker compose run --rm build "$@"
