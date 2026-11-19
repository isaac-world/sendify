# CI/CD pipeline

The diagram below is the target pipeline from `AGENTS.md` §9.2. It is not the workflow that runs today. The repository stays on free tiers for CI minutes and for staging and production hosting until usage or a limit requires a paid plan. Staging deploy, production deploy, and a push-to-`main` workflow are not in this repository.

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

Reqnroll runs inside `backend tests` on the pull request. It is not a separate job, and it does not wait for a merge to `main`.

The only workflow file is `.github/workflows/pr.yml`. It does not run on a push to `main`. There is no Playwright project yet. `tests/Sendify.E2E.Tests/README.md` says those tests come in Phase 3.

Branch protection on `main` requires the check names `backend build and lint` and `web lint and build`. `backend tests` runs on pull requests to `main` and is not in that required list. The branch protection rule is a GitHub repository setting. It is not changed by the workflow file.
