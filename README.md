# Sendify

Sendify matches people who need to send a parcel with travelers who are already making the trip and have room to carry it. One account can act as a sender and as a traveler. The product does not take payment and does not move the parcel.

The repository has the Phase 0 foundation (solution, web shell, local PostgreSQL, architecture notes, and the pull-request build), the Phase 1 domain model, use cases, and initial schema, and the Phase 2 `/api/v1` routes.

## Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0), the current LTS. `global.json` asks for SDK `10.0.404` or a later .NET 10 SDK.
- Node.js 22 or newer.
- Docker with Compose, for PostgreSQL.

The build uses ICU globalisation so Azerbaijani casing (`az-AZ`) is available. Do not set `InvariantGlobalization` to true.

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
npm run dev
```

The shell detects the browser language and falls back to English. The language control stores the choice for the next visit. Azerbaijani, Russian, and English strings are in `public/locales`.

`npm run lint` checks the scripts and confirms every English key exists in `az` and `ru`. `npm run build` type-checks and builds the bundle.

## Tests and CI

```bash
dotnet test Sendify.slnx
```

Pull requests run `.github/workflows/pr.yml`. The jobs named `backend build and lint` and `web lint and build` are unchanged. A third job, `backend tests`, runs `dotnet test Sendify.slnx`. That command includes the xUnit and Reqnroll suites and the API tests, which start PostgreSQL with Testcontainers (`postgres:16.15-alpine`). Docker must be running for those API tests. Playwright stays on `main`.

## Phase 1 behaviour

- Trip status values are `Active`, `Occupied`, and `Cancelled`. Invalid transitions throw `InvalidTripStatusTransitionException`. Use-case handlers translate that into `Result` / `AppResult`.
- A trip expires 24 hours after the travel date ends in `Asia/Baku` (UTC+4, no daylight saving). The instant is stored on `trips.expires_at` in UTC. Matching uses the seven conditions in `AGENTS.md` §4.4. Match listings and contact both reject a trip past `expires_at`.
- City names are trimmed, collapsed, and title-cased with `az-AZ` on write. Matching resolves both sides through `city_aliases` (Bakı/Baku, Gəncə/Ganja, and the other seeded aliases). Unknown names compare as their normalised text. Search keys are stored for a later fuzzy fallback and are not used as the match key.
- OTP codes expire after 5 minutes and lock after 3 wrong attempts. A phone can request at most 3 codes per hour.
- Access tokens last 15 minutes. Refresh tokens last 30 days and are stored as a SHA-256 hash.

## Phase 2 behaviour

- `POST /api/v1/auth/otp/send` and `/verify` register a new phone. `POST /api/v1/auth/refresh` rotates the refresh token. `POST /api/v1/auth/logout` revokes the presented token. Development logs the code with the last 4 digits only. Other environments return 503 until an `IOtpSender` is registered. See [ADR 0001](docs/architecture/adr-0001-otp-delivery.md).
- Trips support create, public read, and owner status changes (`Active`, `Occupied`, `Cancelled`). Send requests support create, public read, and owner close. There is no list-all, field update, or delete route.
- `GET /api/v1/send-requests/{id}/matches` and `GET /api/v1/trips/{id}/matches` are owner-only. They omit trips past `expires_at`.
- `POST /api/v1/contact-events` returns a deeplink. WhatsApp, Telegram, SMS, and Call links include the traveler's number. Email links include the address. Other responses show the last 4 digits.

## Documentation

- [Architecture index](docs/architecture/README.md)
- [Local development notes](docs/guides/local-development.md)
- [API note](docs/api/README.md)

## Later phases

The web screens and the Telegram bot follow this API. Native Android and iOS apps come after the bot.
