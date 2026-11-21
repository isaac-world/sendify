# ADR 0009: Reqnroll for business and domain behaviour

- Status: Accepted
- Date: 2026-11-10
- Pull request: [#82](https://github.com/isaac-world/sendify/pull/82)

## Context

Business rules are written as Gherkin before the use case, then run with the other .NET tests. The first project instructions named SpecFlow. SpecFlow reached end of life on 31 December 2024. Pull request #82 replaced that name with Reqnroll, the maintained Cucumber-style framework for .NET.

## Decision

Business and domain behaviour uses Reqnroll (`Reqnroll.xUnit` 3.3.4) on the xUnit runner.

- Feature files live in `tests/Sendify.Application.Tests/Features/`.
- `reqnroll.json` sets the language to `en`.
- `dotnet test` runs these scenarios with the other xUnit tests. They are not a separate CI job.
- Playwright and TypeScript remain the web end-to-end layer. Reqnroll does not replace Playwright, and Playwright does not replace Reqnroll. No Playwright tests are in the tree yet.

The feature files in the tree are listed in [tests/Sendify.Application.Tests/Features/README.md](../../tests/Sendify.Application.Tests/Features/README.md).

## Alternatives considered

- Staying on SpecFlow. Rejected in pull request #82 because that project is at end of life.
- Using Playwright scenarios as the only behaviour spec. Rejected. The two tools cover different layers.

## Consequences

- A new use case starts with a `.feature` file in the application test project.
- CI already runs Reqnroll inside the `backend tests` job on pull requests to `main`. A Playwright job is still planned for the main branch and is not in `.github/workflows/`.
