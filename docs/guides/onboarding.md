# Onboarding

Start here if you are new to the repository. This page describes the local setup that is in the tree today. Short sentences. Commands are copied from the repository.

The product matches a sender with a traveler. One account can be both. The app does not take payment and does not move the parcel.

Two setups exist. This page is the Dev Container setup: Windows, Ubuntu on WSL, Docker Engine in Ubuntu, Cursor or Visual Studio Code. The [README](../../README.md) also has an Ubuntu shell setup where you install the .NET SDK and Node.js yourself. Use that page for those install steps. This page does not repeat them.

## 1. How the machines fit together

You work on Windows. The code lives in Ubuntu on WSL. Docker Engine runs in that Ubuntu. Docker Desktop is not part of this setup. The README tells you to install Docker Engine inside Ubuntu.

Cursor or Visual Studio Code opens the Ubuntu folder, then reopens it inside a Dev Container. The Dev Container is the toolchain. It is not the database.

The Dev Container image is `mcr.microsoft.com/devcontainers/dotnet:10.0`. Features in `.devcontainer/devcontainer.json` add:

| Feature | What it adds |
| --- | --- |
| `ghcr.io/devcontainers/features/dotnet:2` version `10.0` | .NET SDK 10. `global.json` asks for SDK `10.0.404` or a later .NET 10 SDK (`rollForward` is `latestFeature`). |
| `ghcr.io/devcontainers/features/node:2` version `22` | Node.js 22. The web app asks for Node `>=22`. |
| `ghcr.io/devcontainers/features/docker-outside-of-docker:1` | Docker CLI and Compose v2 (`moby: true`, `dockerDashComposeVersion: v2`). |
| `ghcr.io/devcontainers/features/git:1` | Git from the image OS. |

`DOTNET_SYSTEM_GLOBALIZATION_INVARIANT` is `false`. Azerbaijani casing needs ICU.

PostgreSQL is a Compose service on the Docker engine in Ubuntu. It is not installed inside the Dev Container. A Dev Container session and an Ubuntu session then share one database and the volume `sendify_postgres_data`. The Compose project name in `docker-compose.yml` is `sendify`. The volume key is `postgres_data`.

The Dev Container reaches that database by name. After setup, a container shell exports `ConnectionStrings__Default` and `SENDIFY_CONNECTION_STRING` as `Host=postgres;Port=5432`. The file `.env` keeps `Host=localhost` for a process that runs on Ubuntu. Port `5432` in the `postgres` host name is the port inside the Compose network. `POSTGRES_PORT` is the port published on Ubuntu. Both default to `5432`.

### Ports

Checked against `.devcontainer/devcontainer.json`, `src/Sendify.Api/Properties/launchSettings.json`, `docker-compose.yml`, `docker-compose.override.yml`, and `src/sendify-web/vite.config.ts`.

| Port | Where you open it | What listens |
| --- | --- | --- |
| `5048` | Forwarded from the Dev Container. Label: `API http profile`. | `dotnet run --project src/Sendify.Api --launch-profile http` listens on `http://localhost:5048`. The `https` profile also binds this HTTP URL. |
| `5173` | Forwarded from the Dev Container. Label: `Vite`. | `npm run dev` in `src/sendify-web`. `vite.config.ts` sets port `5173` and proxies `/api` to `http://localhost:5048`. |
| `8080` | Published on Ubuntu. `API_PORT` defaults to `8080`. | The API **container**. Inside that container the process listens on `8080` (`ASPNETCORE_URLS` is `http://+:8080`). |
| `5432` | Published on Ubuntu. `POSTGRES_PORT` defaults to `5432`. Mapped to `5432` in the database container. | `postgres:16.15-alpine`. From Ubuntu the host name is `localhost`. From the Dev Container and from other Compose services the host name is `postgres`. |
| `5050` | Published on Ubuntu. `PGADMIN_PORT` defaults to `5050`. Mapped to port `80` in the pgAdmin container. | pgAdmin, image `dpage/pgadmin4:9.19.0`, from `docker-compose.override.yml`. |
| `7185` | Not forwarded. | HTTPS URL of the `https` launch profile only: `https://localhost:7185`. |
| `4173` | Not forwarded. | `Cors:Origins` includes `http://localhost:4173`. `npm run preview` is `vite preview`. `vite.config.ts` sets this port. |

The bot service has no published port. It has no Telegram features yet.

Daily work uses `5048` and `5173`. Use `8080` when you start the API with `docker compose`, not when you use `dotnet run`.

```mermaid
flowchart TB
  subgraph windows["Windows"]
    browser["Browser"]
    editor["Cursor or Visual Studio Code"]
  end
  subgraph ubuntu["Ubuntu on WSL. Docker Engine runs here."]
    engine["Docker Engine"]
    subgraph compose["Compose project sendify"]
      postgres["PostgreSQL 16.15-alpine. Ubuntu port 5432"]
      apiContainer["API container. Ubuntu port 8080"]
      pgadmin["pgAdmin. Ubuntu port 5050"]
    end
    subgraph devcontainer["Dev Container Sendify"]
      tools[".NET SDK 10, Node.js 22, Docker CLI"]
      apiProcess["dotnet run http profile. Port 5048"]
      vite["npm run dev. Port 5173"]
    end
    testDb["Testcontainers PostgreSQL 16.15-alpine"]
  end
  editor -->|"Reopen in Container"| devcontainer
  browser -->|"Forwarded 5048 and 5173"| devcontainer
  browser -->|"localhost 8080, 5432, and 5050 on Ubuntu"| compose
  apiProcess -->|"Host postgres, port 5432"| postgres
  tools -->|"Host Docker socket"| engine
  engine --> postgres
  engine --> apiContainer
  engine --> pgadmin
  engine --> testDb
```

## 2. Which terminal?

The window has two kinds of terminal. Look at the remote name before you type.

| Remote name | Where you are |
| --- | --- |
| `WSL: Ubuntu` | Ubuntu terminal. Use the distro name from `wsl -l -v`. The README example is `Ubuntu`. |
| `Dev Container: Sendify` | Dev Container terminal. `name` in `.devcontainer/devcontainer.json` is `Sendify`. |

This guide did not open Cursor, so the exact status-bar pixels were not checked. The names above come from the Dev Container `name` and from the README.

| Command | Ubuntu terminal | Dev Container terminal |
| --- | --- | --- |
| `ssh-keygen`, `ssh-add`, `git clone`, `cursor --folder-uri` | Yes. Do these before Reopen in Container. | No. |
| `git pull`, `git switch`, `git push` over SSH | Yes. | Yes, when the SSH agent is forwarded. `ssh-add -l` lists the key in both. |
| `dotnet`, `npm` | No on this path. The container has the SDK and Node. You do not install them on Ubuntu first. | Yes. |
| `docker` and `docker compose` | Yes. This is the Docker engine. | Yes. The CLI talks to the same engine through the host socket. |

If you followed the README's other path and installed the .NET SDK and Node.js on Ubuntu, `dotnet` and `npm` run in the Ubuntu terminal. That path is not this page.

## 3. First-time setup

Do the steps in order. The terminal name is on each step.

### 3.1 Ubuntu: Git, Docker Engine, and a key

**Terminal: Ubuntu**

Install Git and Docker Engine in Ubuntu. The README does not include the `apt` commands for those packages. Install the Dev Containers extension and the WSL extension in Cursor or Visual Studio Code on Windows.

This repository is private. A GitHub SSH key that exists only on Windows is not used here. HTTPS login from Ubuntu also works.

For SSH:

```bash
ls ~/.ssh
```

A `.pub` file means a key exists. `known_hosts` alone does not. If there is no key:

```bash
ssh-keygen -t ed25519
```

Add the public key at [github.com/settings/ssh/new](https://github.com/settings/ssh/new). Copy the `.pub` file only. Then:

```bash
ssh -T git@github.com
```

GitHub's steps are in [Connecting to GitHub with SSH](https://docs.github.com/en/authentication/connecting-to-github-with-ssh).

### 3.2 Ubuntu: clone into the home directory

**Terminal: Ubuntu**

Clone into the Ubuntu home directory, for example `~/sendify`. Clone there. A Windows `C:\` path, or a folder you opened through `\\wsl.localhost\...`, lands in the wrong place.

```bash
git clone git@github.com:isaac-world/sendify.git ~/sendify
cd ~/sendify
```

### 3.3 Ubuntu: load the key, then start Cursor

**Terminal: Ubuntu**

The Dev Containers extension forwards the SSH agent from the Ubuntu terminal that started Cursor. Load the key in that terminal, then start Cursor from the same terminal.

Replace `<Distro>` with the name from `wsl -l -v`. Replace `<user>` with your Ubuntu username.

```bash
eval "$(ssh-agent -s)"
ssh-add ~/.ssh/id_ed25519
ssh-add -l
cursor --folder-uri "vscode-remote://wsl+<Distro>/home/<user>/sendify"
```

`ssh-add -l` lists the key before Cursor starts.

`cursor .` from Ubuntu often fails with `UNC paths are not supported. Defaulting to Windows directory`. That command starts the Windows Cursor program. Use `--folder-uri`.

The other way: Command Palette, **WSL: Open Folder in WSL…**, select the Ubuntu clone, then **Dev Containers: Reopen in Container**. Forwarding still needs this Cursor process to have been started from the Ubuntu terminal where the agent is running.

To keep the agent across reboots, on Ubuntu:

```bash
sudo apt install keychain
```

Add this line to `~/.bashrc`:

```bash
eval "$(keychain --eval --quiet id_ed25519)"
```

Do not bind-mount `~/.ssh`. A bind mount hardcodes a user path and puts the private key inside the container. Do not copy a private key into the container. `.devcontainer/devcontainer.json` has no `mounts` entry for `~/.ssh`.

### 3.4 Reopen in Container

**Where:** Command Palette in Cursor.

Run **Dev Containers: Reopen in Container**. Wait until setup finishes.

The container runs `sh .devcontainer/post-create.sh` (`postCreateCommand` in `devcontainer.json`). You do not type that command for the first start. The user inside the container is `vscode`.

A good log reaches PostgreSQL, applies the migration, and ends with `Dev Container setup finished.`

### 3.5 What `post-create.sh` does

The script calls `.devcontainer/ensure-env.sh`, then prepares the shell, PostgreSQL, the .NET solution, the web app, and the database schema.

`ensure-env.sh`:

1. Copies `.env.example` to `.env` when `.env` is missing. `.env` is gitignored.
2. Fills empty values. Existing non-empty values stay. Defaults: `POSTGRES_USER=sendify`, `POSTGRES_PASSWORD=sendify`, `POSTGRES_DB=sendify`, `POSTGRES_PORT=5432`, `API_PORT=8080`, `ASPNETCORE_ENVIRONMENT=Development`, `DOTNET_ENVIRONMENT=Development`, `PGADMIN_DEFAULT_EMAIL=dev@localhost`, `PGADMIN_DEFAULT_PASSWORD=sendify`, `PGADMIN_PORT=5050`.
3. Sets `ConnectionStrings__Default` to `Host=localhost` when that value is empty. The port is `POSTGRES_PORT`.
4. Generates `SENDIFY_PHONE_ENCRYPTION_KEY`, `SENDIFY_PHONE_LOOKUP_KEY`, and `SENDIFY_JWT_SIGNING_KEY` when they are empty. Each key is 32 bytes, base64, from `openssl rand -base64 32`.
5. Sets `.env` to mode `600`.

`post-create.sh` then:

1. Writes `~/.sendify-devcontainer-env.sh` and sources it from `~/.bashrc` and `~/.profile`. That file exports the same keys, and it exports `ConnectionStrings__Default` and `SENDIFY_CONNECTION_STRING` with host `postgres` and port `5432`.
2. Runs `docker compose up -d postgres` when `docker info` works.
3. Waits until the Postgres container is healthy, then attaches this Dev Container to the Compose network so the name `postgres` resolves.
4. Runs `dotnet restore Sendify.slnx`.
5. Runs `dotnet tool restore` because `.config/dotnet-tools.json` exists. The tool is `dotnet-ef` `10.0.15`.
6. Runs `npm ci --prefix src/sendify-web`.
7. Runs `dotnet ef database update --project src/Sendify.Infrastructure --startup-project src/Sendify.Infrastructure` when a migration file exists and `postgres` resolves. The migration `20261111155411_InitialCreate` is in the tree, so a new container applies that schema, including the collation `az-Latn-AZ-x-icu`.

Open a new Dev Container terminal after setup. The new terminal loads `~/.sendify-devcontainer-env.sh`.

```mermaid
sequenceDiagram
  participant User
  participant Cursor
  participant Script as post-create.sh
  participant Env as ensure-env.sh
  participant Engine as Docker Engine on Ubuntu
  participant Db as postgres service
  User->>Cursor: Dev Containers Reopen in Container
  Cursor->>Script: sh .devcontainer/post-create.sh
  Script->>Env: Create .env when missing, fill empty values, generate keys
  Script->>Engine: docker info
  Script->>Engine: docker compose up -d postgres
  Engine->>Db: Start postgres 16.15-alpine
  Script->>Engine: Attach this container to the postgres network
  Script->>Db: getent hosts postgres
  Script->>Script: dotnet restore Sendify.slnx
  Script->>Script: dotnet tool restore
  Script->>Script: npm ci --prefix src/sendify-web
  Script->>Db: dotnet ef database update
  Script-->>User: Dev Container setup finished.
```

Lines you should see on a normal first start:

- `Created .env from .env.example.` when `.env` was missing
- `Generated <KEY> because it was empty.` for each empty key
- `Local env file is ready`
- `PostgreSQL is reachable at postgres:5432.`
- `Restoring the solution.`
- `Restoring local .NET tools.`
- `Installing web dependencies.`
- `Applying EF Core migrations.`
- `Dev Container setup finished.`

These lines are a problem:

- `Docker is not reachable from this container. PostgreSQL was not started.`
- `docker compose up postgres failed.`
- `Could not attach this container to <network>.`
- `PostgreSQL did not become reachable as host postgres.`
- `Migrations are present, but PostgreSQL is not reachable. Skipping database update.`

`No EF Core migrations yet` would mean the migration files are missing. They are in the tree.

### 3.6 Warnings that can still be a success

The README recorded these on a start that finished correctly:

- Docker may print `InvalidDefaultArgInFrom` about `$BASE_IMAGE`. The API Dockerfile and the bot Dockerfile in this repository do not contain `$BASE_IMAGE`. The README still lists the warning as harmless when the container comes up.
- `Failed executing DbCommand` against `__EFMigrationsHistory` is normal on a new database when EF then applies `20261111155411_InitialCreate` and reports `Done.`
- `dotnet tool restore` may say a newer `dotnet-ef` (version 11) is available. This project stays on `10.0.15` in `.config/dotnet-tools.json`.
- `npm ci` may report vulnerabilities and suggest `npm audit fix --force`. Skip that command.

Success is PostgreSQL reachable, the migration applied, and the line `Dev Container setup finished.`

### 3.7 Check Git inside the container

**Terminal: Dev Container**

```bash
ssh-add -l
ssh -T git@github.com
```

`ssh-add -l` lists the key. `~/.ssh` containing only `known_hosts` is expected. The private key stays on Ubuntu.

If the agent is not forwarded, run git from the Ubuntu terminal in the same folder.

## 4. Daily workflow

**Terminal: Dev Container** for `dotnet` and `npm`.

**Terminal: Ubuntu or Dev Container** for git, when `ssh-add -l` lists a key.

Pull and switch branch:

```bash
git pull
git switch <branch-name>
```

Run the API:

```bash
dotnet run --project src/Sendify.Api --launch-profile http
```

The `http` profile sets `ASPNETCORE_ENVIRONMENT=Development` and listens on `http://localhost:5048`.

Open these URLs in the browser:

- Swagger UI: [http://localhost:5048/swagger](http://localhost:5048/swagger)
- OpenAPI: [http://localhost:5048/openapi/v1.json](http://localhost:5048/openapi/v1.json)

A request to `/` returns 404. Product routes are under `/api/v1/`. The route list is in [docs/api/README.md](../api/README.md).

In Development the API log prints:

```text
Development OTP for phone ending 4567 is 123456
```

The message template is `Development OTP for phone ending {Last4} is {Code}`. The HTTP response does not contain the code. Copy the code from the API log into `POST /api/v1/auth/otp/verify`. The same send and verify calls create an account for a new number and sign in an existing number. The send response looks the same either way. Outside Development the sender is `UnconfiguredOtpSender` and the API returns 503 `otp.delivery_unavailable`.

The API returns 503 `api.not_configured` for `/api` when the connection string or any of the three `SENDIFY_*` keys is empty. Setup writes those values into the container shell.

Run the web shell in a second Dev Container terminal:

```bash
cd src/sendify-web
npm run dev
```

Open [http://localhost:5173](http://localhost:5173). Sign in from the home page. On the English screen, choose Poland and enter `512 345 678`. The API log prints the code. The verify screen shows the last 4 digits. Resend waits 30 seconds on that screen. A correct code opens the placeholder dashboard. Sign out, then use the same number and a new code from the log to sign in again. `/traveler` and `/sender` are placeholders. The dev server proxies `/api` to `http://localhost:5048`. Set `VITE_API_BASE_URL` in `src/sendify-web/.env` when the browser should call the API directly. The steps are in [src/sendify-web/README.md](../../src/sendify-web/README.md).

Run tests. See the next section.

```bash
dotnet test Sendify.slnx
```

pgAdmin, when you want it:

**Terminal: Dev Container or Ubuntu**, from the repository root.

```bash
docker compose up -d pgadmin
```

Open `http://localhost:5050`. Sign in with `PGADMIN_DEFAULT_EMAIL` and `PGADMIN_DEFAULT_PASSWORD`. Register a server with host `postgres`, port `5432`, and the user, password, and database from `.env`. Use the host name `postgres`. Inside the pgAdmin container, `localhost` is pgAdmin itself. More detail is in [local development](local-development.md).

To run the API as a container instead of `dotnet run`:

```bash
docker compose up -d --build api
```

That process is `http://localhost:8080`. Swagger is `http://localhost:8080/swagger`.

## 5. Tests

`Sendify.slnx` contains four test projects. `dotnet test Sendify.slnx` runs all of them. Reqnroll runs inside the application test project. It is not a separate command.

| Project | What it covers | Database |
| --- | --- | --- |
| `tests/Sendify.Domain.Tests` | Domain rules. xUnit, FluentAssertions. References Domain only. | None. |
| `tests/Sendify.Application.Tests` | Use cases and Reqnroll scenarios. In-memory fakes in `Support/InMemorySendify.cs`. | None. |
| `tests/Sendify.Infrastructure.Tests` | Phone encryption, JWT claims, and the EF model. The model test uses a connection string and does not open PostgreSQL. | None. |
| `tests/Sendify.Api.Tests` | HTTP routes through `WebApplicationFactory<Program>`. | A new PostgreSQL container. |

One project:

```bash
dotnet test tests/Sendify.Domain.Tests
dotnet test tests/Sendify.Application.Tests
dotnet test tests/Sendify.Infrastructure.Tests
dotnet test tests/Sendify.Api.Tests
```

**Terminal: Dev Container.** The API tests also need the Docker engine.

### Reqnroll

The package is `Reqnroll.xUnit` `3.3.4`. `tests/Sendify.Application.Tests/reqnroll.json` sets the feature language to `en`.

Feature files:

- `Features/Auth/UserRegistration.feature`
- `Features/Contact/SenderInitiatesContact.feature`
- `Features/Matching/CityAliasResolution.feature`
- `Features/Matching/TripMatching.feature`
- `Features/SendRequests/SendRequestPosting.feature`
- `Features/Trips/TripPosting.feature`
- `Features/Trips/TripStatusTransitions.feature`

Playwright tests live in `src/sendify-web/e2e/`. From `src/sendify-web`, run `npx playwright install chromium` and `npm run test:e2e`. The suite starts the Development API and Vite unless `E2E_BASE_URL` is set. It reads OTP codes from the Development log only.

### Testcontainers

`tests/Sendify.Api.Tests/Support/ApiTestSupport.cs` builds the database like this:

```csharp
new PostgreSqlBuilder("postgres:16.15-alpine").Build()
```

`InitializeAsync` calls `StartAsync`. The factory passes `_postgres.GetConnectionString()` into the API. It does not read `.env`. It does not use host `postgres`. It does not use the Compose volume `sendify_postgres_data`.

The image tag matches Compose (`postgres:16.15-alpine`). The container is a new one. Test data stays out of the database you use for `dotnet run`. The package version is `Testcontainers.PostgreSql` `4.16.0`.

`SendifyApiFactory` is one collection, `SendifyApi`. These classes share that one container: `AuthEndpointTests`, `TripEndpointTests`, `SendRequestEndpointTests`, `MatchAndContactEndpointTests`. `DevelopmentOtpSenderTests` does not start a container. The factory forces the Development environment, replaces `IOtpSender` with `CapturingOtpSender`, and replaces the clock. API tests do not read the Development OTP log line. `DisposeAsync` stops the container.

Why the tests do not use the Compose database: a throwaway database keeps test rows out of `sendify_postgres_data`, and CI does not need your `.env` or a running Compose project.

### How the test reaches Docker

`.devcontainer/devcontainer.json` enables `docker-outside-of-docker` major version `1`. The feature definition read for this guide is version `1.10.2` from the features repository. That definition bind-mounts the host socket `/var/run/docker.sock` to `/var/run/docker-host.sock` in the container. The install script links that socket to `/var/run/docker.sock` and may proxy it with `socat` so the `vscode` user can use it. This repository does not set `socketPath`.

`post-create.sh` uses that same Docker CLI (`docker info`, `docker compose`). Containers started this way run on the Ubuntu Docker engine, beside the Dev Container.

The test code does not set a Docker host, a network, or `TESTCONTAINERS_HOST_OVERRIDE`. `.devcontainer/devcontainer.json` does not set them either. The connection string is whatever `GetConnectionString()` returns after Docker publishes the container.

The `backend tests` job on pull request `#87` completed successfully on `ubuntu-latest` (Actions run `43297951142`). On that runner the test process and Docker are on the same machine. This guide did not run the API tests inside a Dev Container, so it does not claim the published port is reachable from the Dev Container shell.

```mermaid
sequenceDiagram
  participant Tests as Dev Container test process
  participant Socket as Host Docker socket
  participant Engine as Docker Engine on Ubuntu
  participant Db as Throwaway postgres 16.15-alpine
  participant Api as WebApplicationFactory
  Tests->>Socket: PostgreSqlBuilder StartAsync
  Socket->>Engine: Create the container on the host engine
  Engine->>Db: Start postgres 16.15-alpine
  Db-->>Tests: GetConnectionString
  Tests->>Api: ConnectionStrings Default from that string
  Note over Tests,Api: IOtpSender is CapturingOtpSender
  Api->>Db: Development startup applies migrations, then HTTP tests run
  Tests->>Engine: DisposeAsync stops the container
```

### CI

`.github/workflows/pr.yml` runs on a pull request whose base branch is `main`. It does not run on a push, and it does not run when the pull request targets another branch.

Four jobs start with no `needs` link. They use `ubuntu-latest`.

| Job name | What it runs | Required on `main` |
| --- | --- | --- |
| `backend build and lint` | `dotnet restore`, `dotnet build Sendify.slnx` Release, `dotnet format Sendify.slnx --verify-no-changes` | Yes |
| `backend tests` | `dotnet test Sendify.slnx --configuration Release` | No |
| `web lint and build` | In `src/sendify-web`: `npm ci`, `npm run lint`, `npm test`, `npm run build`. Node.js 22. | Yes |
| `web e2e` | PostgreSQL service, `Sendify.Api`, Chromium, and `npm run test:e2e` in `src/sendify-web`. | No |

The required names come from the branch protection summary on `main`. `backend tests` is not in that list. Both .NET jobs install the SDK with `actions/setup-dotnet` and `global-json-file: global.json`. The workflow does not hard-code a .NET version. The workflow file does not install Docker and does not start Compose. The API tests start their own container, so that job needs a Docker daemon on the runner. The same job has succeeded on `ubuntu-latest`.

`npm run lint` is oxlint plus a check that every English key exists in each other locale. `npm test` runs Vitest. `npm run build` is `tsc -b` and the Vite build. `npm run test:e2e` runs Playwright.

There is no second workflow file. Reqnroll is part of `dotnet test` on the pull request. It is not a job that waits for `main`. Playwright runs in the `web e2e` job on the pull request. The diagram in [docs/architecture/cicd-pipeline.md](../architecture/cicd-pipeline.md) includes later deploy steps. Those steps are the target pipeline. They are not jobs in the repository today.

```mermaid
flowchart TD
  pr["Pull request to main"] --> build["backend build and lint. Required check"]
  pr --> tests["backend tests. dotnet test. Not a required check"]
  pr --> web["web lint and build. Required check"]
  pr --> e2e["web e2e. Playwright Chromium. Not a required check"]
```

## 6. OTP limits

Checked in `src/Sendify.Domain/Common/Policies.cs`, `OtpChallenge`, and `RequestRegistrationOtpHandler`.

| Rule | Value | Result |
| --- | --- | --- |
| Code length | 6 digits (`OtpPolicy.CodeLength`, format `D6`) | The log line shows the code. |
| Lifetime | 5 minutes (`OtpPolicy.Lifetime`) | After that, verify returns 401 `otp.expired`. |
| Wrong tries | 3 (`OtpPolicy.MaxAttempts`) | The third wrong code locks the challenge. That response is 429 `otp.locked`. |
| Sends | 3 per phone per hour (`OtpPolicy.MaxSendsPerWindow`, `OtpPolicy.SendWindow`) | The count is challenges for that phone with `CreatedAt` after now minus one hour. A fourth send in that hour returns 429 `otp.rate_limited`. |
| Resend on the verification screen | 30 seconds (`resendCooldownSeconds`) | The button waits in the browser. The API does not enforce those 30 seconds. The hourly cap above is the server limit. |

A phone that already has an account still receives a code. The send body is `{ "expiresAt" }` for a new number and for an existing number. Verify then creates the user or signs in the existing user and returns new access and refresh tokens.

Access tokens last 15 minutes. Refresh tokens last 30 days. A new sign-in does not revoke refresh tokens that are still active.

## 7. Troubleshooting

### `dotnet: command not found`

You are in the Ubuntu terminal. The remote name is `WSL: Ubuntu`. Open a terminal whose remote name is `Dev Container: Sendify`. `dotnet` and `npm` are inside the container on this setup.

### `UNC paths are not supported. Defaulting to Windows directory`

You ran `cursor .` from Ubuntu. That starts Windows Cursor. Use the `cursor --folder-uri` command in section 3.3. The clone stays under `/home/<user>/sendify`.

### `Permission denied (publickey)` or no SSH key in the container

Git over SSH in the container uses the Ubuntu agent. `~/.ssh` with only `known_hosts` is expected.

**Terminal: Ubuntu**, in the same terminal that will start Cursor:

```bash
eval "$(ssh-agent -s)"
ssh-add ~/.ssh/id_ed25519
ssh-add -l
```

`ssh-add -l` lists the key. Start Cursor from that terminal, then Reopen in Container. Inside the container, `ssh-add -l` lists the same key.

If it does not, run git from the Ubuntu terminal. Do not copy the private key into the container.

### `POSTGRES_PASSWORD` is empty

`docker-compose.yml` sets `POSTGRES_PASSWORD` from `${POSTGRES_PASSWORD}` and has no default. An empty password makes Compose warn. The database image refuses to initialise. That can leave a bad `sendify_postgres_data` volume.

`post-create.sh` fills an empty password with `sendify` before it starts Postgres. Let that script create `.env`. If you run `docker compose` yourself on Ubuntu first, set `POSTGRES_PASSWORD` in `.env` before the first start. This repository does not document a command that deletes the volume.

### OTP looks wrong

Wait for a new code after 5 minutes. Three wrong codes lock the challenge. Three codes per phone per hour is the send limit. The code is only in the API log, and only when the environment is Development. The HTTP body does not include it.

### API routes return 503 `api.not_configured`

The connection string or one of `SENDIFY_PHONE_ENCRYPTION_KEY`, `SENDIFY_PHONE_LOOKUP_KEY`, and `SENDIFY_JWT_SIGNING_KEY` is empty. Open a new Dev Container terminal so it loads `~/.sendify-devcontainer-env.sh`. In an Ubuntu shell, export `ConnectionStrings__Default` with `Host=localhost` and the three keys from `.env`.

### PostgreSQL host name

In the Dev Container shell, the host name is `postgres` and the port is `5432`. On Ubuntu, the host name is `localhost` and the port is `POSTGRES_PORT` (default `5432`). `.env` keeps the localhost string. The container shell file keeps the `postgres` string. Both point at the same Compose database when the defaults are in place.
