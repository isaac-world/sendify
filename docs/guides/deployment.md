# Deployment

This page says what is running today and what is still a plan. It does not pick a host. Open Question #1 (Supabase, Railway, or self-hosted PostgreSQL) and the production host are still open.

Sendify is free for people at launch. See [ADR 0008](../architecture/adr-0008-free-at-launch.md). Stay on a free tier, including production, until usage or a limit requires a paid plan. The [CI/CD pipeline](../architecture/cicd-pipeline.md) names Railway, Render, and Fly.io as examples of hosts that have a free tier. None of them is selected, and none of them is configured in this repository.

## What you can run today

Local development uses Docker Compose. The steps are in the [onboarding guide](onboarding.md) and the [local development notes](local-development.md).

| Piece | Where it is | What it does today |
| --- | --- | --- |
| PostgreSQL 16 | `docker-compose.yml`, image `postgres:16.15-alpine` | The application database. Published on port 5432 unless `POSTGRES_PORT` says otherwise. |
| API | `src/Sendify.Api/Dockerfile` and the `api` Compose service | Listens on port 8080 inside the container. The host port defaults to 8080 (`API_PORT`). |
| Bot | `src/Sendify.Bot/Dockerfile` and the `bot` Compose service | The process stays running. It has no Telegram features and no published port. |
| pgAdmin | `docker-compose.override.yml` | Optional local admin UI on port 5050. |
| Web app | `src/sendify-web` | Vite on port 5173 in development. Compose does not serve the built web app. |

There is no deploy workflow, no container registry, and no staging or production environment in the repository. The only GitHub Actions file is `.github/workflows/pr.yml`, and it runs on pull requests to `main`.

## Settings the API needs

Copy `.env.example` to `.env` for a local run. Do not commit `.env`.

The API returns 503 `api.not_configured` for `/api` when the connection string or any of these keys is empty:

| Setting | Purpose |
| --- | --- |
| `ConnectionStrings__Default` | PostgreSQL connection string |
| `SENDIFY_PHONE_ENCRYPTION_KEY` | 32-byte key, base64, for the phone number |
| `SENDIFY_PHONE_LOOKUP_KEY` | 32-byte HMAC key, base64, for phone lookup |
| `SENDIFY_JWT_SIGNING_KEY` | 32-byte key, base64, for access tokens |
| `SENDIFY_TELEGRAM_BOT_TOKEN` | Bot token used to verify Mini App `initData`. Empty until Telegram sign-in is enabled |
| `SENDIFY_TELEGRAM_INITDATA_MAX_AGE_SECONDS` | Freshness window for `auth_date`. Empty uses 86400 |

Compose also reads `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB`, `POSTGRES_PORT`, `API_PORT`, `ASPNETCORE_ENVIRONMENT`, and `DOTNET_ENVIRONMENT`. An empty `POSTGRES_PASSWORD` makes the database image refuse to initialise.

Outside Development, OTP send returns 503 `otp.delivery_unavailable` until an `IOtpSender` is registered. The SMS provider is Open Question #2. See [ADR 0001](../architecture/adr-0001-otp-delivery.md).

## Schema

In Development the API applies EF Core migrations on startup. Other environments do not. Before a non-Development host starts, apply the schema with `dotnet ef database update` against that host's database. The command is in the [README](../../README.md).

City columns need the collation `az-Latn-AZ-x-icu`. The initial migration creates it.

## HTTPS

`UseHttpsRedirection` runs when the environment is not Development. Local Compose publishes plain HTTP. A public HTTPS certificate, a reverse proxy, and a domain name are not set up. Do not invent them here.

## What is planned, and not built

The target pipeline is drawn in [CI/CD pipeline](../architecture/cicd-pipeline.md). In short, after a merge to `main` the plan is to run the same checks plus Playwright, and on a version tag to build an image, deploy to staging on a free tier, and deploy to production after a manual approval. None of those jobs exist yet.

Also still open:

- Which company hosts PostgreSQL (Open Question #1).
- Which company hosts the API, the bot, and the web app.
- Where a container image would be published.
- How production backups and restores work.
- The SMS provider (Open Question #2).
- Terms, privacy, and the other Phase 6 legal pages. They are not in this repository.

Until those choices exist, deploy means the local Compose file on a developer machine.
