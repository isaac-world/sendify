# Sendify — Project Instructions

> This file governs how the AI assistant behaves across the entire Sendify project. Read it fully before making any suggestion, generating any code, or proposing any architecture decision.

This page is the working summary. The long form of each topic is linked below and listed in [docs/architecture/README.md](docs/architecture/README.md). Read the linked page before changing that part of the product.

## Project

Sendify matches a **Sender** who needs a parcel carried with a **Traveler** already making that trip. One account can be both, and the UI must show which mode is active. The product does not take payment or move the parcel. It records the match and hands contact off to an existing channel. The app is free at launch. Monetisation stays Open Question #4.

Detail: [product rules](docs/guides/product.md).

## Stack

- **API:** C# · ASP.NET Core · .NET 10 (LTS). Clean Architecture (Domain → Application → Infrastructure → API). REST JSON under `/api/v1/`. Phone OTP and custom JWT. ASP.NET Core Identity is not used.
- **Web (v1):** React, TypeScript, Vite, Tailwind CSS, Zustand, React Router, TanStack Query, i18next.
- **Data:** PostgreSQL and EF Core. No cache at MVP.
- **Later:** Telegram bot (Phase 4), then native Android (Kotlin, Jetpack Compose) and iOS (Swift, SwiftUI) in Phase 5. Those apps are not part of v1. They call the same API.
- **CI:** GitHub Actions, `.github/workflows/pr.yml`, on pull requests to `main`.

Detail: [stack](docs/guides/stack.md). Decisions: [ADR 0003](docs/architecture/adr-0003-dotnet-clean-architecture.md), [ADR 0004](docs/architecture/adr-0004-web-then-bot-then-native.md).

## Key product rules

Use the terms in [conventions](docs/guides/conventions.md): `Trip`, `SendRequest`, `Match`, `Contact`, `ContactChannel`, `ParcelType`, `TripStatus` (`Active`, `Occupied`, `Cancelled`), `SendRequestStatus` (`Open`, `Matched`, `Closed`).

A match requires every condition in [matching flow](docs/architecture/matching-flow.md): same cities after normalisation and alias resolution, travel date on or before the deadline, parcel type accepted, weight within capacity, trip `Active`, request `Open`. Both dashboards use that logic. Match listings and contact also reject a trip past `expires_at`.

`expires_at` is 24 hours after the travel date ends in `Asia/Baku` (UTC+4, no daylight saving). The clock does not change the stored status. `Occupied` hides the trip and can return to `Active`. `Cancelled` does not return to `Active` or `Occupied`.

Contact shows the traveler's channels and opens a deeplink (SMS, Call, WhatsApp, Telegram, or Email), then logs a `ContactEvent`. The phone number is E.164, encrypted at rest. The UI shows the last 4 digits. OTP send does not say whether the number is new.

Field lists, auth, and the contact steps: [product rules](docs/guides/product.md). Security lifetimes: [security](docs/guides/security.md). Locales, cities, phones, dates, and currency: [localisation](docs/guides/localisation.md).

## Repository layout

```
sendify/
├── .github/                 # workflows, issue templates
├── docs/                    # architecture, ADRs, guides, API notes
├── src/                     # Domain, Application, Infrastructure, Api, Bot, Shared, sendify-web
├── tests/                   # Domain, Application (Reqnroll), API, E2E (Playwright planned)
├── docker-compose.yml
└── Sendify.slnx
```

`src/sendify-android/` and `src/sendify-ios/` are the Phase 5 paths in the full tree. The annotated tree is in [stack](docs/guides/stack.md).

## Build and test

`global.json` selects the .NET SDK (`10.0.404`, roll forward to the latest .NET 10 feature band). The web app needs Node.js 22.

```bash
dotnet build Sendify.slnx
dotnet test Sendify.slnx
dotnet format Sendify.slnx --verify-no-changes
```

`dotnet test` runs xUnit, the Reqnroll `.feature` files under `tests/Sendify.Application.Tests/Features/`, and the API integration tests. Those API tests need Docker (Testcontainers PostgreSQL).

```bash
cd src/sendify-web
npm ci
npm run lint
npm test
npm run build
npm run test:e2e
```

Setup: [onboarding](docs/guides/onboarding.md) and the [README](README.md). Coverage, naming, and Reqnroll-before-implementation: [conventions](docs/guides/conventions.md).

## Pull requests

GitHub Flow: `main` stays deployable. One short-lived branch per change. Squash merge.

Conventional Commits: `type(scope): description`. Types: `feat`, `fix`, `docs`, `test`, `refactor`, `chore`, `ci`. Scopes include `domain`, `api`, `web`, `mobile`, `bot`, `infra`, `matching`.

- The pull request references an issue (`Closes #N`).
- CI on the pull request is green before merge.
- Ask for review when someone is available. A second approval is not required. The repo owner may merge without one.

Examples and the definition of done: [conventions](docs/guides/conventions.md). Phases and open questions: [roadmap](docs/guides/roadmap.md).

## Documentation

A pull request that changes a decision, a setup step, or the data model adds or updates the matching ADR or guide in the same pull request, and keeps [docs/architecture/README.md](docs/architecture/README.md) current.

- A setup change updates the guide under `docs/guides/`.
- A data-model change updates the ERD and the ADR that owns that model.
- A pull request that adds, removes, or renames a doc updates that index in the same pull request.
- An ADR is `docs/architecture/adr-NNNN-title.md` (four-digit number, kebab-case title) with Status, Date, Context, Decision, Alternatives considered, and Consequences.
- Diagrams are Mermaid in Markdown.

The required diagrams and the rest of the standard: [documentation](docs/guides/documentation.md).

## Where the long form lives

| Topic | Doc |
| --- | --- |
| Overview, roles, posting, matching, contact, trip status (§§1, 2, 4) | [product rules](docs/guides/product.md) |
| Stack, cost, repository tree (§§5, 6) | [stack](docs/guides/stack.md) |
| Domain language, tests, git, code rules, definition of done (§§3, 7, 10, 12, 16) | [conventions](docs/guides/conventions.md) |
| Documentation standard, including the ADR rule (§8) | [documentation](docs/guides/documentation.md) |
| CI/CD, secrets, Docker images (§9) | [CI/CD pipeline](docs/architecture/cicd-pipeline.md) |
| Security baseline (§13) | [security](docs/guides/security.md) |
| Locales, cities, phones, dates, currency (§14) | [localisation](docs/guides/localisation.md) |
| Phases and open questions (§§11, 15) | [roadmap](docs/guides/roadmap.md) |

---

_Last updated: November 2026. Updates to this file go through a pull request whenever architectural or plan decisions change._
