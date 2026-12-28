# CI/CD pipeline

The diagram below is the target pipeline (§9.2). It is not the workflow that runs today. The repository stays on free tiers for CI minutes and for staging and production hosting until usage or a limit requires a paid plan. Staging deploy, production deploy, and a push-to-`main` workflow are not in this repository. The written target, the environments, secrets, and Docker notes are in [CI/CD strategy](#cicd-strategy) below.

```mermaid
flowchart TD
    pr["Pull request to main"] --> prChecks["Lint, build, unit tests, and integration tests"]
    prChecks --> merge["Merge to main"]
    merge --> mainChecks["Target: those checks, plus Playwright web E2E"]
    mainChecks --> tag["Tag vX.Y.Z"]
    tag --> image["Build the Docker image and push it to the registry"]
    image --> staging["Deploy to staging on a free tier"]
    staging --> approval["Manual approval"]
    approval --> prod["Deploy to production on a free tier until a limit requires otherwise"]
```

| Environment | Where it runs | Purpose |
| --- | --- | --- |
| dev | Docker Compose on a developer machine | Daily development |
| staging | A free tier such as Railway or Render | QA and demos |
| production | A free tier until usage or a limit requires a paid host | Live users |

## What runs today

`.github/workflows/pr.yml` runs on pull requests to `main`:

- `backend build and lint`: `dotnet build Sendify.slnx` and `dotnet format Sendify.slnx --verify-no-changes`
- `backend tests`: `dotnet test Sendify.slnx --configuration Release`, which runs the xUnit and Reqnroll suites and the API integration tests against PostgreSQL in Testcontainers (`postgres:16.15-alpine`)
- `web lint and build`: oxlint, a check that every other locale contains every English translation key, Vitest, and `tsc` plus the Vite build
- `web e2e`: Chromium Playwright tests against PostgreSQL, `Sendify.Api` in Development, and `sendify-web`

Both .NET jobs install the SDK with `actions/setup-dotnet@v4` and `global-json-file: global.json`. The workflow does not hard-code a .NET version. `global.json` asks for SDK `10.0.404` and rolls forward to the latest .NET 10 feature band (`rollForward` is `latestFeature`).

Reqnroll runs inside `backend tests` on the pull request. It is not a separate job, and it does not wait for a merge to `main`.

The only workflow file is `.github/workflows/pr.yml`. It does not run on a push to `main`. Playwright tests live in `src/sendify-web/e2e/` and run in the `web e2e` job. `tests/Sendify.E2E.Tests/README.md` points at that suite.

Branch protection on `main` requires the check names `backend build and lint` and `web lint and build`. `backend tests` runs on pull requests to `main` and is not in that required list. The branch protection rule is a GitHub repository setting. It is not changed by the workflow file.

## CI/CD strategy

The sections below are the CI/CD strategy from the project instructions (§9). The job names that run today are in [What runs today](#what-runs-today).

## 9. CI/CD Strategy

### 9.1 Platform

**GitHub Actions** — free for public repos; generous free minutes for private repos.

### 9.2 Pipeline Structure

```
PR → [lint + build + unit tests + integration tests]
         ↓ (merge to main)
     [all above + Reqnroll BDD specs + Playwright web E2E tests]
         ↓ (tag vX.Y.Z)
     [build Docker image → push to registry → deploy to staging]
         ↓ (manual approval)
     [deploy to production]
```

That block is the target pipeline. The workflow in the repository today is `.github/workflows/pr.yml`, and it runs only on pull requests to `main`. Reqnroll runs inside the `backend tests` job on that pull request. Playwright runs in the `web e2e` job on that same pull request. There is no deploy job yet. Details are in `docs/architecture/cicd-pipeline.md`.

### 9.3 Environments

|Environment|Hosting|Purpose|
|---|---|---|
|`dev`|Docker Compose (local)|Daily development|
|`staging`|Free tier (Railway, Render, or equivalent)|QA, demo|
|`production`|Free tier for as long as it is enough; paid hosting only when usage or limits require it|Live users|

Stay on those free tiers, including production, until usage or limits require a paid plan. Railway, Render, and Fly.io are examples of hosts to start on a free tier.

### 9.4 Secrets Management

- GitHub Actions Secrets for CI
- `.env` files (never committed) for local dev
- Provide `.env.example` with all required keys (no values)

### 9.5 Docker

- Every service ships as a Docker image
- `docker-compose.yml` covers: API, Bot, PostgreSQL, (optional) pgAdmin
- Multi-stage Dockerfiles to keep image sizes small

---
