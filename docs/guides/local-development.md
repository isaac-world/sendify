# Local development

The repository [README](../../README.md) has the copy-paste setup for the .NET SDK, Node.js, PostgreSQL, the API, the bot, and the web shell. This page adds the connection details that are easy to miss.

## PostgreSQL from the host

`docker compose up -d postgres` publishes PostgreSQL 16 on port 5432 unless `POSTGRES_PORT` says otherwise. From the host, the server name is `localhost`. From another Compose service, the server name is `postgres` and the port is 5432.

Set `POSTGRES_PASSWORD` in `.env` before the first start. The database image refuses to initialise when that password is empty. An empty `POSTGRES_USER` or `POSTGRES_DB` falls back to `sendify`.

## pgAdmin

`docker compose up -d pgadmin` starts pgAdmin from `docker-compose.override.yml`. Open `http://localhost:5050` and sign in with `PGADMIN_DEFAULT_EMAIL` and `PGADMIN_DEFAULT_PASSWORD`.

Register a server with these values:

| Field | Value |
| --- | --- |
| Host | `postgres` |
| Port | `5432` |
| Username | the `POSTGRES_USER` value, or `sendify` |
| Password | the `POSTGRES_PASSWORD` value |
| Maintenance database | the `POSTGRES_DB` value, or `sendify` |

Use the hostname `postgres`, not `localhost`. pgAdmin is on the Compose network. `localhost` inside that container is pgAdmin itself.

## API and bot processes

`dotnet run --project src/Sendify.Api --launch-profile http` listens on `http://localhost:5048`. `dotnet run --project src/Sendify.Bot` stays running until you stop it. Neither process has product behaviour yet.

When `ConnectionStrings__Default` is empty, the host starts without opening PostgreSQL. Compose fills that variable for the containers with the host name `postgres`.

## Web shell

From `src/sendify-web`, `npm run dev` serves the shell. English, Azerbaijani, and Russian strings live in `public/locales/{lang}/translation.json`. `npm run lint` fails when a key in `en` is missing from `az` or `ru`.

## Dev Container

The repository [README](../../README.md) explains how to reopen the folder in a Dev Container. Inside that container, PostgreSQL is the Compose service `postgres` on port `5432`. The shell exports `ConnectionStrings__Default` and `SENDIFY_CONNECTION_STRING` with that host. `.env` keeps `Host=localhost` for a process on the host. Values already present in `.env` stay in place. Empty `SENDIFY_PHONE_ENCRYPTION_KEY`, `SENDIFY_PHONE_LOOKUP_KEY`, and `SENDIFY_JWT_SIGNING_KEY` values are filled with 32-byte base64 keys. When `src/Sendify.Infrastructure/Persistence/Migrations` contains a migration and PostgreSQL answers at `postgres:5432`, `post-create.sh` runs `dotnet ef database update` and applies the initial schema. `docker compose` from the repository root on the host still uses `docker-compose.yml` and `docker-compose.override.yml` only.
