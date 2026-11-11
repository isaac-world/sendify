# Sendify

Sendify matches people who need to send a parcel with travelers who are already making the trip and have room to carry it. One account can act as a sender and as a traveler. The product does not take payment and does not move the parcel.

The repository has the Phase 0 foundation (solution, web shell, local PostgreSQL, architecture notes, and the pull-request build) and the Phase 1 domain model, use cases, and initial schema.

## Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0), the current LTS. `global.json` asks for SDK `10.0.404` or a later .NET 10 SDK.
- Node.js 22 or newer.
- Docker with Compose, for PostgreSQL.

The build uses ICU globalisation so Azerbaijani casing (`az-AZ`) is available. Do not set `InvariantGlobalization` to true.

## Dev Container

Cursor and Visual Studio Code open this repository in the environment described by `.devcontainer/devcontainer.json`. With the Dev Containers extension installed, open the folder and run **Dev Containers: Reopen in Container**. When Docker Engine runs in Ubuntu on WSL, open the folder from that WSL distro so the container can use its Docker socket.

The image is `mcr.microsoft.com/devcontainers/dotnet:10.0` (git, OpenSSL, and ICU). Features add the latest .NET 10 SDK, Node.js 22, and the Docker CLI with Compose. `global.json` asks for SDK `10.0.404` or a later .NET 10 SDK. Globalization stays on ICU. `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT` is false.

The first start runs `.devcontainer/post-create.sh`. That script copies `.env.example` to `.env` when `.env` is missing, fills the local defaults shown below when a value is empty, and generates `SENDIFY_PHONE_ENCRYPTION_KEY`, `SENDIFY_PHONE_LOOKUP_KEY`, and `SENDIFY_JWT_SIGNING_KEY` when those variables are empty. Each key is 32 bytes, base64. A value already stored in `.env` stays as it is. `.env` is gitignored.

PostgreSQL is still the Compose service from `docker-compose.yml`, started with the host Docker engine. `docker compose` from the repository root on the host is unchanged. Inside the Dev Container the shell exports `ConnectionStrings__Default` and `SENDIFY_CONNECTION_STRING` with host `postgres` and port `5432`. `.env` keeps `Host=localhost` for a process on the host. `dotnet run` and `dotnet ef` in a container shell use the `postgres` host.

Port 5173 (Vite) and port 5048 (API http profile) are forwarded from the Dev Container. Compose still publishes the API on port 8080, PostgreSQL on port 5432, and pgAdmin on port 5050 on the Docker host.

`post-create.sh` restores the `dotnet-ef` tool and runs `dotnet ef database update` for `src/Sendify.Infrastructure` when a migration is present and PostgreSQL is reachable at `postgres:5432`. The initial migration is in the tree, so a new container applies that schema, including the `az-Latn-AZ-x-icu` collation. If PostgreSQL is not reachable, that step is skipped and the rest of setup still finishes.

## Repository layout

| Path | Role |
| --- | --- |
| `src/Sendify.Domain` | Entities, value objects, and matching. |
| `src/Sendify.Application` | Use cases. References Domain and Shared. |
| `src/Sendify.Infrastructure` | EF Core, PostgreSQL, phone encryption, and the initial migration. |
| `src/Sendify.Api` | ASP.NET Core host. No product routes yet. |
| `src/Sendify.Bot` | Worker stub. No Telegram features yet. |
| `src/Sendify.Shared` | Shared request and response contracts. |
| `src/sendify-web` | React, TypeScript, Vite, Tailwind, React Router, Zustand, TanStack Query, and i18next. |
| `tests/` | xUnit and Reqnroll. Feature files live in `tests/Sendify.Application.Tests/Features/`. |
| `docs/architecture/` | C4 diagrams, ERD, matching flow, contact journey, and CI/CD. |
| `.devcontainer/` | Dev Container definition for Cursor and Visual Studio Code. |

Android (Kotlin and Jetpack Compose) and iOS (Swift and SwiftUI) come in a later phase. Their folders are not in this tree.

## Run PostgreSQL

```bash
cp .env.example .env
```

Set a local password in `.env`. This sample is for a developer machine:

```bash
POSTGRES_USER=sendify
POSTGRES_PASSWORD=sendify
POSTGRES_DB=sendify
POSTGRES_PORT=5432
API_PORT=8080
ASPNETCORE_ENVIRONMENT=Development
DOTNET_ENVIRONMENT=Development
ConnectionStrings__Default=Host=localhost;Port=5432;Database=sendify;Username=sendify;Password=sendify
PGADMIN_DEFAULT_EMAIL=dev@localhost
PGADMIN_DEFAULT_PASSWORD=sendify
PGADMIN_PORT=5050
```

Start the database:

```bash
docker compose up -d postgres
```

PostgreSQL 16 listens on `localhost:5432`. The Compose service name is `postgres`.

Stop it with `docker compose stop postgres`. Data stays in the `postgres_data` volume.

## Apply the schema

```bash
dotnet tool restore
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=sendify;Username=sendify;Password=sendify"
dotnet ef database update --project src/Sendify.Infrastructure --startup-project src/Sendify.Infrastructure
```

`dotnet ef` reads `SENDIFY_CONNECTION_STRING`, then `ConnectionStrings__Default`. The default is the compose database above.

Generate three 32-byte keys before a host process stores phones or signs tokens:

```bash
openssl rand -base64 32
```

Set them as `SENDIFY_PHONE_ENCRYPTION_KEY`, `SENDIFY_PHONE_LOOKUP_KEY`, and `SENDIFY_JWT_SIGNING_KEY`. Phone numbers are stored as AES-GCM ciphertext. A separate HMAC supports lookup. The last 4 digits are stored beside the ciphertext for display. A one-way hash is not the stored phone number.

The API registers the database only when the connection string and all three keys are set. With any of them empty, the API and bot still start and do not open PostgreSQL.

City columns use the PostgreSQL collation `az-Latn-AZ-x-icu`, created by the initial migration. Compose currently pins `postgres:16.15-alpine`. That migration needs an image whose ICU data can create `az-Latn-AZ`. If the Alpine image refuses the collation, use the Debian `postgres:16` image for that database.

## pgAdmin

pgAdmin is defined in `docker-compose.override.yml`, so a normal `docker compose` command on a developer machine can see it.

```bash
docker compose up -d pgadmin
```

Open `http://localhost:5050`. Sign in with the email and password from `.env`. Add a server whose host is `postgres`, port `5432`, using the same user, password, and database. More detail is in [docs/guides/local-development.md](docs/guides/local-development.md).

## API and bot

The API and bot images are built from the Dockerfiles under `src/`. They start without product endpoints or Telegram behaviour.

```bash
docker compose up -d --build api bot
```

The API container listens on `http://localhost:8080`. A request to `/` returns 404 until product routes exist.

To run the projects on the host instead, export `ConnectionStrings__Default` from `.env` and then:

```bash
dotnet run --project src/Sendify.Api --launch-profile http
dotnet run --project src/Sendify.Bot
```

The http profile listens on `http://localhost:5048`.

Restore and build the whole solution:

```bash
dotnet build Sendify.slnx
```

## Web

```bash
cd src/sendify-web
npm ci
npm run dev
```

The shell detects the browser language and falls back to English. The language control stores the choice for the next visit. Azerbaijani, Russian, and English strings are in `public/locales`.

`npm run lint` checks the scripts and confirms every English key exists in `az` and `ru`. `npm run build` type-checks and builds the bundle.

## Tests and CI

```bash
dotnet test Sendify.slnx
```

Pull requests run `.github/workflows/pr.yml`: backend build and `dotnet format`, plus the web lint and build. That workflow does not run the unit tests. Reqnroll scenarios for registration, trips, send requests, matching, city aliases, and contact are in `tests/Sendify.Application.Tests/Features/`. Playwright runs on `main` once those web scenarios exist.

## Phase 1 behaviour

- Trip status values are `Active`, `Occupied`, and `Cancelled`. Invalid transitions throw `InvalidTripStatusTransitionException`. Use-case handlers translate that into `Result` / `AppResult`.
- A trip expires 24 hours after the travel date ends in `Asia/Baku` (UTC+4, no daylight saving). The instant is stored on `trips.expires_at`. Matching still uses the seven conditions in `AGENTS.md` §4.4. Contact rejects an expired trip. A later job can hide expired trips from dashboards by reading `expires_at`.
- City names are trimmed, collapsed, and title-cased with `az-AZ` on write. Matching resolves both sides through `city_aliases` (Bakı/Baku, Gəncə/Ganja, and the other seeded aliases). Unknown names compare as their normalised text. Search keys are stored for a later fuzzy fallback and are not used as the match key.
- OTP codes expire after 5 minutes and lock after 3 wrong attempts. A phone can request at most 3 codes per hour. HTTP OTP routes are not in this phase.
- Access tokens last 15 minutes. Refresh tokens last 30 days and are stored as a SHA-256 hash. There is no refresh HTTP endpoint yet.

## Documentation

- [Architecture index](docs/architecture/README.md)
- [Local development notes](docs/guides/local-development.md)
- [API note](docs/api/README.md)

## Later phases

The API routes, the web screens, and the Telegram bot follow this domain phase. Native Android and iOS apps come after the bot.
