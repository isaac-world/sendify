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

`.github/workflows/pr.yml` is the Phase 0 pull request workflow:

- Backend: `dotnet build Sendify.slnx` and `dotnet format Sendify.slnx --verify-no-changes`
- Web: oxlint, a check that `az` and `ru` contain every English translation key, and `tsc` plus the Vite build

Unit tests, integration tests, Reqnroll scenarios, and Playwright are not executed on pull requests yet. Reqnroll is referenced so later feature files have a runner. Playwright is reserved for the `main` pipeline.

Requiring this workflow to pass before merge is a branch protection rule on `main`. That rule is a GitHub repository setting. It is not changed by the workflow file.
