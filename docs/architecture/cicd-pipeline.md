# CI/CD pipeline

GitHub Actions runs the pipeline. The repository stays on free tiers for CI minutes and for staging and production hosting until usage or a limit requires a paid plan. Playwright web end-to-end tests run after merge to `main`. They do not run on pull requests.

```mermaid
flowchart TD
    pr["Pull request to main"] --> prChecks["Lint, build, unit tests, and integration tests"]
    prChecks --> merge["Merge to main"]
    merge --> mainChecks["Those checks, plus Reqnroll and Playwright web E2E"]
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
- `backend tests`: `dotnet test Sendify.slnx`, which runs the xUnit and Reqnroll suites and the API integration tests against PostgreSQL in Testcontainers
- `web lint and build`: oxlint, a check that `az` and `ru` contain every English translation key, and `tsc` plus the Vite build

The two job names `backend build and lint` and `web lint and build` stay as they are. Branch protection on `main` requires those names. Playwright stays on the `main` pipeline.

Requiring this workflow to pass before merge is a branch protection rule on `main`. That rule is a GitHub repository setting. It is not changed by the workflow file.
