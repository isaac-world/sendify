# Local development

New developers start with the [onboarding guide](onboarding.md). That page is the Windows, WSL, Docker Engine, and Dev Container walkthrough.

The repository [README](../../README.md) has the [Open in a Dev Container](../../README.md#open-in-a-dev-container) checklist, and the copy-paste setup for an Ubuntu shell that installs the .NET SDK, Node.js, and Docker itself. This page adds the connection details that are easy to miss. Dev Container users follow that checklist. .NET and Node are already inside the container.

## PostgreSQL from the host

`docker compose up -d postgres` publishes PostgreSQL 16 on port 5432 unless `POSTGRES_PORT` says otherwise. From Ubuntu, the server name is `localhost`. From another Compose service, and from a shell inside the Dev Container, the server name is `postgres` and the port is 5432.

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

`dotnet run --project src/Sendify.Api --launch-profile http` listens on `http://localhost:5048`. `dotnet run --project src/Sendify.Bot` stays running until you stop it. The bot process still has no Telegram features.

Export `ConnectionStrings__Default` and the three base64 keys from `.env` before the API stores a phone or signs a token. Set `SENDIFY_TELEGRAM_BOT_TOKEN` before Mini App `initData` verification. `SENDIFY_TELEGRAM_INITDATA_MAX_AGE_SECONDS` defaults to 86400. In Development the API applies migrations on startup and logs each OTP as `Development OTP for phone ending {Last4} is {Code}`. Copy that code into `POST /api/v1/auth/otp/verify`. The HTTP response does not contain the code. Outside Development, OTP send returns 503 until an `IOtpSender` implementation is registered.

OpenAPI is `http://localhost:5048/openapi/v1.json`. Swagger UI is `http://localhost:5048/swagger`. The route list and curl examples are in [docs/api/README.md](../api/README.md).

When the connection string or any key is empty, the host starts without opening PostgreSQL. Requests under `/api` then return 503 `api.not_configured`. Compose passes the connection string and the three keys into the API and bot containers. The database host name inside Compose is `postgres`.

## Web app

From `src/sendify-web`, `npm run dev` serves the app on port 5173 and proxies `/api` to `http://localhost:5048`. Start the API with `dotnet run --project src/Sendify.Api --launch-profile http` in another terminal. On the English screen, choose Poland and enter `512 345 678` (`+48512345678`). Copy the code from the API log. The verify screen shows the last 4 digits. Resend waits 30 seconds on that screen. The API still allows 3 codes per phone per hour. The same number can sign in again after sign-out. The send response does not say whether the number is new. Details and the optional `VITE_API_BASE_URL` setting are in [src/sendify-web/README.md](../../src/sendify-web/README.md).

The first visit follows the browser language and falls back to English. The language menu shows each language in its own name (English, Azərbaycan, Русский, Українська, ქართული, Türkçe, Oʻzbekcha, Türkmen, Қазақша). The choice is stored in `localStorage` under `sendify.locale`. The theme control stores `system`, `light`, or `dark` under `sendify.theme`. Strings live in `public/locales/{lang}/translation.json`. `npm run lint` fails when a key in `en` is missing from another locale. `npm test` runs Vitest.

## Playwright end-to-end tests

From `src/sendify-web`, install Chromium once with `npx playwright install chromium`, then run `npm run test:e2e`. By default the suite starts `Sendify.Api` in Development on port 5048 and the Vite app on port 5173. PostgreSQL must already accept the connection string from the environment or the repository `.env`. The tests read the code from the Development log line `Development OTP for phone ending {Last4} is {Code}`. The HTTP response does not contain the code. The starter writes that log to `src/sendify-web/e2e/.otp-api.log` and refuses to run when the environment is Production. When the phone and JWT keys are unset, it reuses the local development keys in `src/sendify-web/e2e/.dev-keys.json` so a later run can still read phones stored by an earlier run. That file is gitignored.

Set `E2E_BASE_URL` to run the same suite against a deployed site, for example staging once it exists. Also set `E2E_OTP_LOG_PATH` to a Development API log for that environment. Do not point the suite at Production, and do not add an OTP value to any HTTP response.

## Dev Container

Follow the [Open in a Dev Container](../../README.md#open-in-a-dev-container) checklist in the README. Clone into the Ubuntu home directory and open that folder from Ubuntu. The Docker host in these notes is Ubuntu, where Docker Engine runs, not Windows.

Git over SSH inside the container uses the Ubuntu SSH agent. Before **Dev Containers: Reopen in Container**, load the key in an Ubuntu terminal and start Cursor from that same terminal. Replace `<Distro>` with the name from `wsl -l -v` (Samir's distro name is `Ubuntu`) and `<user>` with your Ubuntu username.

```bash
eval "$(ssh-agent -s)"
ssh-add ~/.ssh/id_ed25519
ssh-add -l
cursor --folder-uri "vscode-remote://wsl+<Distro>/home/<user>/sendify"
```

`ssh-add -l` should list the key before Cursor starts. The Dev Containers extension forwards that agent. Inside the container, `ssh-add -l` should list the key and `ssh -T git@github.com` should greet you. `~/.ssh` containing only `known_hosts` is expected. The private key stays on Ubuntu.

To keep the agent across reboots, on Ubuntu run `sudo apt install keychain` and add `eval "$(keychain --eval --quiet id_ed25519)"` to `~/.bashrc`.

Do not bind-mount `~/.ssh`. A bind mount hardcodes a user path and exposes the private key inside the container. Never copy a private key into the container. If the agent is not forwarded, run git commands from the Ubuntu terminal in the same folder.

The recommended path is `.devcontainer/post-create.sh` after **Dev Containers: Reopen in Container**. That script creates `.env` when it is missing, fills empty local defaults and empty `SENDIFY_*` keys, and runs `dotnet ef database update` when a migration is present and PostgreSQL answers at `postgres:5432`. Inside the container the shell exports `ConnectionStrings__Default` and `SENDIFY_CONNECTION_STRING` with host `postgres` and port `5432`. `.env` keeps `Host=localhost` for a process on Ubuntu. Values already stored in `.env` stay in place.

A Dev Container session and a normal Ubuntu session share the Compose `postgres` service and the `sendify_postgres_data` volume. `docker compose` from the repository root on Ubuntu still uses `docker-compose.yml` and `docker-compose.override.yml` only.

If you start Compose yourself on Ubuntu before opening the container, set `POSTGRES_PASSWORD` in `.env` first. An empty password is the case in [PostgreSQL from the host](#postgresql-from-the-host): Compose warns, the image usually refuses to initialize, and the first volume can be unusable.
