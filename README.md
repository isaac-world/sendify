# Sendify

Sendify matches people who need to send a parcel with travelers who are already making the trip and have room to carry it. One account can act as a sender and as a traveler. The product does not take payment and does not move the parcel.

The repository has the Phase 0 foundation (solution, web shell, local PostgreSQL, architecture notes, and the pull-request build), the Phase 1 domain model, use cases, and initial schema, and the Phase 2 `/api/v1` routes.

New developers: start with the [onboarding guide](docs/guides/onboarding.md). It explains the Windows, Ubuntu on WSL, Docker Engine, and Dev Container setup, which terminal runs each command, how tests use PostgreSQL, and the errors that show up on a first clone.

## Prerequisites

Two setups. Pick the one you are using.

**Dev Container, including Windows with Docker Engine in Ubuntu on WSL.** Install Git inside Ubuntu, Docker Engine inside Ubuntu, Cursor or Visual Studio Code, the Dev Containers extension, and the WSL extension. This private repository also needs GitHub access from that Ubuntu distro. The container provides the .NET SDK and Node.js. You do not install them on the machine first. Follow [Open in a Dev Container](#open-in-a-dev-container).

**Ubuntu shell, without a Dev Container.**

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0), the current LTS. `global.json` asks for SDK `10.0.404` or a later .NET 10 SDK.
- Node.js 22 or newer.
- Docker with Compose, for PostgreSQL.

The build uses ICU globalisation so Azerbaijani casing (`az-AZ`) is available. Do not set `InvariantGlobalization` to true.

## Dev Container

### Open in a Dev Container

1. On Ubuntu, install Git and Docker Engine. On Windows, install Cursor or Visual Studio Code, the Dev Containers extension, and the WSL extension. The container supplies .NET and Node.
2. Give this Ubuntu distro its own access to the private repo. A GitHub SSH key that exists only on Windows is unused here. HTTPS login from Ubuntu also works. For SSH: `ls ~/.ssh`. A `.pub` file means a key exists. `known_hosts` alone does not. If there is no key, run `ssh-keygen -t ed25519`, add the public key at [github.com/settings/ssh/new](https://github.com/settings/ssh/new), then run `ssh -T git@github.com`. GitHub's steps are in [Connecting to GitHub with SSH](https://docs.github.com/en/authentication/connecting-to-github-with-ssh). Copy the `.pub` file only.
3. Clone into the Ubuntu home directory, for example `~/sendify`. Clone there rather than on a Windows `C:\` path or under `\\wsl.localhost\...`. Opening the folder through a Windows file-dialog UNC path lands in the wrong place.
4. Before opening the container, load the SSH key into an agent in an Ubuntu terminal, then start Cursor from that same terminal. The Dev Containers extension forwards that agent into the container. Replace `<Distro>` with the name from `wsl -l -v` (Samir's distro name is `Ubuntu`) and `<user>` with your Ubuntu username.

   ```bash
   eval "$(ssh-agent -s)"
   ssh-add ~/.ssh/id_ed25519
   ssh-add -l
   cursor --folder-uri "vscode-remote://wsl+<Distro>/home/<user>/sendify"
   ```

   `ssh-add -l` should list the key before Cursor starts. `cursor .` from Ubuntu often fails with `UNC paths are not supported. Defaulting to Windows directory` because that launches the Windows Cursor command. The other way: Command Palette, **WSL: Open Folder in WSL…**, select the Ubuntu clone, then **Dev Containers: Reopen in Container**. Forwarding still needs this Cursor process to have been started from the Ubuntu terminal where the agent is running.
5. Run **Dev Containers: Reopen in Container** and wait until setup finishes. A good log reaches PostgreSQL, applies the migration (or skips that step only because PostgreSQL was down), and ends with `Dev Container setup finished.` The lines that look like failures and are still a success are under [What a successful first start looks like](#what-a-successful-first-start-looks-like).
6. Inside the container, `ssh-add -l` should list the key and `ssh -T git@github.com` should greet you. `~/.ssh` containing only `known_hosts` is expected. The private key stays on Ubuntu.

   To keep the agent across reboots, on Ubuntu run `sudo apt install keychain` and add this line to `~/.bashrc`:

   ```bash
   eval "$(keychain --eval --quiet id_ed25519)"
   ```

   Do not bind-mount `~/.ssh`. A bind mount hardcodes a user path and exposes the private key inside the container. Never copy a private key into the container. If the agent is not forwarded, run git commands from the Ubuntu terminal in the same folder.
7. In container terminals, start the API and the web shell:

   ```bash
   dotnet run --project src/Sendify.Api --launch-profile http
   ```

   ```bash
   cd src/sendify-web && npm run dev
   ```

   The API is [http://localhost:5048](http://localhost:5048). The web shell is [http://localhost:5173](http://localhost:5173). A Windows browser uses those forwarded ports. OpenAPI is [http://localhost:5048/openapi/v1.json](http://localhost:5048/openapi/v1.json) and Swagger UI is [http://localhost:5048/swagger](http://localhost:5048/swagger). In Development the API log prints `Development OTP for phone ending {Last4} is {Code}`. The route list is in [docs/api/README.md](docs/api/README.md).

### Image and tools

The image is `mcr.microsoft.com/devcontainers/dotnet:10.0` (git, OpenSSL, and ICU). Features add the latest .NET 10 SDK, Node.js 22, and the Docker CLI with Compose. `global.json` asks for SDK `10.0.404` or a later .NET 10 SDK. Globalization stays on ICU. `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT` is false.

### PostgreSQL and `.env`

The recommended path is step 5 above. Reopen in the container and let `.devcontainer/post-create.sh` create `.env` when it is missing, fill empty local defaults and empty `SENDIFY_*` keys, start or reach PostgreSQL, and run `dotnet ef database update` when a migration is present and PostgreSQL is reachable at `postgres:5432`. Each generated key is 32 bytes, base64. A value already stored in `.env` stays as it is. `.env` is gitignored.

PostgreSQL stays on the root Compose service on purpose. In these notes, the Docker host is the Linux where Docker Engine runs (Ubuntu on WSL), not Windows. A Dev Container session and a normal Ubuntu session share the same database and the `sendify_postgres_data` volume. The container is the toolchain. It talks to the existing `postgres` service on port 5432. `docker compose` from the repository root on Ubuntu still uses `docker-compose.yml` and `docker-compose.override.yml` only.

Inside the Dev Container the shell exports `ConnectionStrings__Default` and `SENDIFY_CONNECTION_STRING` with host `postgres` and port `5432`. `.env` keeps `Host=localhost` for a process on Ubuntu. `dotnet run` and `dotnet ef` in a container shell use the `postgres` host.

Port 5173 (Vite) and port 5048 (API http profile) are forwarded from the Dev Container. Compose still publishes the API on port 8080, PostgreSQL on port 5432, and pgAdmin on port 5050 on Ubuntu.

`post-create.sh` restores the `dotnet-ef` tool and runs `dotnet ef database update` for `src/Sendify.Infrastructure` when a migration is present and PostgreSQL is reachable at `postgres:5432`. The initial migration is in the tree, so a new container applies that schema, including the `az-Latn-AZ-x-icu` collation. If PostgreSQL is not reachable, that step is skipped and the rest of setup still finishes.

If you start Compose yourself on Ubuntu before opening the container, copy `.env.example` to `.env` and set `POSTGRES_PASSWORD` first. An empty password produces Compose warnings. The official image usually refuses to initialize, and that can leave a bad first volume (`sendify_postgres_data`). That manual start is a caveat. The recommended path is still the container's `post-create.sh`.

### What a successful first start looks like

These lines showed up on a start that finished correctly:

- Docker may print `InvalidDefaultArgInFrom` about `$BASE_IMAGE`. The container can still start. That warning is harmless when the container comes up.
- `Failed executing DbCommand` against `__EFMigrationsHistory` is normal on a new database when EF then acquires a lock, applies `20261111155411_InitialCreate`, and reports `Done.`
- `dotnet tool restore` may say a newer `dotnet-ef` (version 11) is available. This project stays on the version in `.config/dotnet-tools.json`, currently `10.0.15`.
- `npm ci` may report vulnerabilities and suggest `npm audit fix --force`. Skip that command.

Success is PostgreSQL reachable, the migration applied (or skipped only because PostgreSQL was down), and the line `Dev Container setup finished.`

## Repository layout

| Path | Role |
| --- | --- |
| `src/Sendify.Domain` | Entities, value objects, and matching. |
| `src/Sendify.Application` | Use cases. References Domain and Shared. |
| `src/Sendify.Infrastructure` | EF Core, PostgreSQL, phone encryption, and the initial migration. |
| `src/Sendify.Api` | ASP.NET Core API. Routes live under `/api/v1/`. |
| `src/Sendify.Bot` | Worker stub. No Telegram features yet. |
| `src/Sendify.Shared` | Shared request and response contracts. |
| `src/sendify-web` | React, TypeScript, Vite, Tailwind, React Router, Zustand, TanStack Query, and i18next. |
| `tests/` | xUnit, Reqnroll, and API integration tests. Feature files live in `tests/Sendify.Application.Tests/Features/`. |
| `docs/architecture/` | C4 diagrams, ERD, matching flow, contact journey, and CI/CD. |
| `.devcontainer/` | Dev Container definition for Cursor and Visual Studio Code. |

Android (Kotlin and Jetpack Compose) and iOS (Swift and SwiftUI) come in a later phase. Their folders are not in this tree.

## Run PostgreSQL

This section is for an Ubuntu shell when you are not using a Dev Container. The Dev Container path starts PostgreSQL from `.devcontainer/post-create.sh`. If you run Compose yourself, set `POSTGRES_PASSWORD` in `.env` first. An empty password produces Compose warnings, the image usually refuses to initialize, and that can leave a bad `sendify_postgres_data` volume.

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

The API and bot images are built from the Dockerfiles under `src/`. The bot image still has no Telegram behaviour. Put the three base64 keys in `.env` before `docker compose` starts the API. Compose passes them through. In Development the API applies the schema on startup.

```bash
docker compose up -d --build api bot
```

The API container listens on `http://localhost:8080`. OpenAPI is `http://localhost:8080/openapi/v1.json`. Swagger UI is `http://localhost:8080/swagger`. A request to `/` returns 404. Product routes are under `/api/v1/`. In Development the API log prints `Development OTP for phone ending {Last4} is {Code}`. That line is the only place the code appears. See [docs/api/README.md](docs/api/README.md).

To run the projects on the host instead, export `ConnectionStrings__Default` and the three keys from `.env` and then:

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
npm test
npm run dev
```

The dev server is [http://localhost:5173](http://localhost:5173) and proxies `/api` to the API on port 5048. The first visit follows the browser language and falls back to English. The language control stores the choice for the next visit. Launch languages are English, Azerbaijani, Russian, Ukrainian, Georgian, Turkish, Uzbek, Turkmen, and Kazakh, in `public/locales`. Sign-in steps are in [src/sendify-web/README.md](src/sendify-web/README.md).

`npm test` runs Vitest. `npm run lint` checks the scripts and confirms every English key exists in each other locale. `npm run build` type-checks and builds the bundle.

## Tests and CI

```bash
dotnet test Sendify.slnx
```

Pull requests to `main` run `.github/workflows/pr.yml`. The jobs are `backend build and lint`, `backend tests`, `web lint and build`, and `web e2e`. `backend tests` runs `dotnet test Sendify.slnx`. That command includes the xUnit and Reqnroll suites and the API tests, which start PostgreSQL with Testcontainers (`postgres:16.15-alpine`). Docker must be running for those API tests. The web job runs `npm run lint`, `npm test`, and `npm run build`. The `web e2e` job runs `npm run test:e2e` in Chromium against PostgreSQL, the Development API, and the Vite app. Branch protection on `main` requires `backend build and lint` and `web lint and build`. No workflow runs on a push to `main`.

## Phase 1 behaviour

- Trip status values are `Active`, `Occupied`, and `Cancelled`. Invalid transitions throw `InvalidTripStatusTransitionException`. Use-case handlers translate that into `Result` / `AppResult`.
- A trip expires 24 hours after the travel date ends in `Asia/Baku` (UTC+4, no daylight saving). The instant is stored on `trips.expires_at` in UTC. Matching uses the seven conditions in [product rules](docs/guides/product.md) (§4.4). Match listings and contact both reject a trip past `expires_at`.
- City names are trimmed, collapsed, and title-cased with `az-AZ` on write. Matching resolves both sides through `city_aliases` (Bakı/Baku, Gəncə/Ganja, and the other seeded aliases). Unknown names compare as their normalised text. Search keys are stored for a later fuzzy fallback and are not used as the match key.
- OTP codes expire after 5 minutes and lock after 3 wrong attempts. A phone can request at most 3 codes per hour.
- Access tokens last 15 minutes. Refresh tokens last 30 days and are stored as a SHA-256 hash.

## Phase 2 behaviour

- `POST /api/v1/auth/otp/send` and `/verify` create an account for a new phone and sign in an existing phone. The send response looks the same either way. `POST /api/v1/auth/refresh` rotates the refresh token. `POST /api/v1/auth/logout` revokes the presented token. Development logs the code with the last 4 digits only. Other environments return 503 until an `IOtpSender` is registered. See [ADR 0001](docs/architecture/adr-0001-otp-delivery.md) and [ADR 0005](docs/architecture/adr-0005-phone-otp-jwt.md).
- Trips support create, public read, and owner status changes (`Active`, `Occupied`, `Cancelled`). Send requests support create, public read, and owner close. There is no list-all, field update, or delete route.
- `GET /api/v1/send-requests/{id}/matches` and `GET /api/v1/trips/{id}/matches` are owner-only. They omit trips past `expires_at`.
- `POST /api/v1/contact-events` returns a deeplink. WhatsApp, Telegram, SMS, and Call links include the traveler's number. Email links include the address. Other responses show the last 4 digits.

## Documentation

The [architecture index](docs/architecture/README.md) lists every doc.

- [Onboarding](docs/guides/onboarding.md)
- [Local development notes](docs/guides/local-development.md)
- [Deployment](docs/guides/deployment.md) — what runs today, and the hosting choices that are still open
- [API note](docs/api/README.md)

## Later phases

The web screens and the Telegram bot follow this API. Native Android and iOS apps come after the bot.
