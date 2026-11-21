# ADR 0011: A Dev Container for development

- Status: Accepted
- Date: 2026-11-12
- Pull request: [#86](https://github.com/isaac-world/sendify/pull/86)

## Context

The web app needs the .NET 10 SDK, Node.js 22, and a Docker engine that can start PostgreSQL. Windows with Ubuntu on WSL is a common setup for this repository. Installing those tools by hand is easy to get wrong, and a database created inside an editor container would not be the same database an Ubuntu shell uses.

## Decision

`.devcontainer/devcontainer.json` defines a Dev Container named Sendify for Cursor and Visual Studio Code.

- The image is `mcr.microsoft.com/devcontainers/dotnet:10.0`.
- Features add the .NET 10 SDK, Node.js 22, the Docker CLI with Compose v2 (`docker-outside-of-docker`), and git.
- `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT` is `false`, so Azerbaijani casing works.
- Ports 5173 (Vite) and 5048 (the API http profile) are forwarded.
- `post-create.sh` creates `.env` when it is missing, fills empty local defaults and empty `SENDIFY_*` keys, starts the Compose PostgreSQL service, and applies EF migrations when PostgreSQL answers at `postgres:5432`.

PostgreSQL stays in the root Compose file. It is not installed in the Dev Container image. A Dev Container session and an Ubuntu session share the `sendify_postgres_data` volume.

The [onboarding guide](../guides/onboarding.md) is the Windows, WSL, and Dev Container walkthrough. The [README](../../README.md) also documents an Ubuntu shell where .NET and Node are installed on the machine.

## Alternatives considered

- Installing PostgreSQL inside the Dev Container image. Not chosen. The database remains the Compose service so both sessions share one volume.
- Making the Dev Container the only supported setup. Not chosen. The README keeps the Ubuntu shell path for people who install the SDK and Node themselves.

## Consequences

- Git over SSH inside the container uses the host SSH agent. The guides tell you not to copy a private key into the container and not to bind-mount `~/.ssh`.
- API tests start their own Testcontainers database. They do not write into `sendify_postgres_data`.
- The container is a toolchain. `docker compose` from the repository root still uses `docker-compose.yml` and `docker-compose.override.yml` only.
