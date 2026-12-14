# Dev / build container

A reproducible build environment for Newsarr. It pins the .NET SDK that
`src/global.json` requires (**6.0.4xx**) plus Node 22 / yarn 1.22, so you do not
need to install the right SDK on your host.

## Why

`src/global.json` pins SDK `6.0.405`. A host with a different SDK (e.g. .NET 11)
cannot build the solution. This container always uses .NET 6.

## Usage

```bash
# Build the image (once, or after changing the Dockerfile)
docker compose -f docker/dev/docker-compose.yml build

# Everything goes through the wrapper:
docker/dev/run.sh dotnet --info
docker/dev/run.sh dotnet build src/Sonarr.sln -c Debug
docker/dev/run.sh dotnet test src/NzbDrone.Core.Test/Sonarr.Core.Test.csproj -c Debug
docker/dev/run.sh bash          # interactive shell in the repo

# Frontend (uses the repo's existing yarn.lock)
docker/dev/run.sh yarn install --frozen-lockfile --network-timeout 120000
docker/dev/run.sh yarn run build --env production

# Run the app on http://localhost:8989 (needs the frontend built first)
docker compose -f docker/dev/docker-compose.yml up app
```

The repository is bind-mounted at `/workspace`, so build output lands in
`_output` / `_temp` on the host. The container runs as your host user, and the
NuGet cache lives in `.docker-cache/nuget` (git-ignored).

## Notes

- `docker/dev/run.sh` only runs one-off commands. Use `up app` for the
  long-running server.
- The `app` service stores its config/data in named Docker volumes
  (`newsarr-config`, `newsarr-data`), separate from any host install.
- **Always build the solution, then test with `--no-build`.** Building a single
  `.csproj` directly fails StyleCop (SA1200) because `$(SolutionDir)/stylecop.json`
  is only resolved for a solution build:

  ```bash
  docker/dev/run.sh dotnet build src/Sonarr.sln -c Debug
  docker/dev/run.sh dotnet test src/Sonarr.sln -c Debug --no-build --filter "FullyQualifiedName~SomeFixture"
  ```
- The test rig (Wikidata fixtures, indexer fixtures, Prowlarr, samples) is
  documented in `docs/test-rig.md`.
