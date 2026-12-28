# Documentation index

This page lists every Markdown doc in the repository. One line each. Diagrams are Mermaid inside those files.

A pull request that adds, removes, or renames a doc updates this index in the same pull request. A pull request that changes a decision, a setup step, or the data model also updates the matching ADR or guide. The rule is in [`AGENTS.md`](../../AGENTS.md) and in [documentation standards](../guides/documentation.md).

## Project instructions

| Doc | What it covers |
| --- | --- |
| [AGENTS.md](../../AGENTS.md) | Working summary: product, stack, layout, how to build and test, pull requests, and the documentation rule |
| [README](../../README.md) | What the repository contains, and how to run it on an Ubuntu shell or in the Dev Container |
| [Pull request template](../../.github/pull_request_template.md) | Summary, then the UI checklist for a web change |

## Architecture

| Doc | What it covers |
| --- | --- |
| [C4 context](c4-context.md) | Senders, travelers, Sendify, the OTP SMS provider, and the contact apps |
| [C4 containers](c4-containers.md) | Web app, API, Telegram bot, PostgreSQL, and the two later native apps |
| [Entity-relationship diagram](erd.md) | User, Trip, SendRequest, ContactEvent, CityAlias, OTP challenge, and refresh token |
| [Matching flow](matching-flow.md) | The seven conditions that make a match, plus expiry |
| [Contact journey](user-journey-contact.md) | A sender contacting a traveler through a deeplink |
| [CI/CD pipeline](cicd-pipeline.md) | The pull-request workflow, the target pipeline, secrets, and Docker images |

## Decision records

| Doc | What it decides |
| --- | --- |
| [ADR 0001 — OTP delivery](adr-0001-otp-delivery.md) | SMS stays behind `IOtpSender` until a provider is chosen |
| [ADR 0002 — PostgreSQL](adr-0002-postgresql.md) | PostgreSQL and EF Core; the host is still open |
| [ADR 0003 — .NET 10 and Clean Architecture](adr-0003-dotnet-clean-architecture.md) | .NET 10 LTS, ASP.NET Core, and the project references |
| [ADR 0004 — Web, then bot, then native](adr-0004-web-then-bot-then-native.md) | v1 is the web app; the bot is next; Android and iOS follow as two native apps |
| [ADR 0005 — Phone OTP and JWT](adr-0005-phone-otp-jwt.md) | One OTP flow signs in a new number and an existing number; the web refresh token is an httpOnly cookie |
| [ADR 0006 — Encrypted phone numbers](adr-0006-encrypted-phone-numbers.md) | The E.164 value is encrypted; the UI shows the last 4 digits |
| [ADR 0007 — Off-platform contact](adr-0007-off-platform-contact.md) | A deeplink and a `ContactEvent`; no in-app chat |
| [ADR 0008 — Free at launch](adr-0008-free-at-launch.md) | No payments and no logistics in the product |
| [ADR 0009 — Reqnroll](adr-0009-reqnroll.md) | Reqnroll for behaviour specs; Playwright stays a separate layer |
| [ADR 0010 — Solution file](adr-0010-solution-file.md) | `Sendify.slnx` is the solution CI and the Dev Container use |
| [ADR 0011 — Dev Container](adr-0011-dev-container.md) | The editor container is the toolchain; PostgreSQL stays in Compose |
| [ADR 0012 — Design tokens](adr-0012-tailwind-design-tokens.md) | Parcel Pine tokens in `design/tokens.json`. The UI follows Material 3, the Apple HIG, and Fluent |
| [ADR 0013 — Language endonyms](adr-0013-language-endonyms.md) | The language menu shows each language in its own name |
| [ADR 0014 — Theme](adr-0014-theme.md) | `sendify.theme` stores `system`, `light`, or `dark` |
| [ADR 0015 — OTP resend limits](adr-0015-otp-resend-limits.md) | 30 seconds on the verification screen; 3 codes per hour on the server |
| [ADR 0016 — Locales and phone countries](adr-0016-locales-and-phone-countries.md) | The nine launch locales and the nine countries on the phone picker |
| [ADR 0017 — Telegram Mini App and bot](adr-0017-telegram-mini-app-and-bot.md) | Phase 4 wraps `sendify-web` as a Mini App and runs a bot that calls `/api/v1/`. WhatsApp Flows and Meta Messenger stay out of scope |

## Guides

| Doc | What it covers |
| --- | --- |
| [Product rules](../guides/product.md) | Overview, roles, trip and send-request fields, matching, contact, and trip status |
| [Stack](../guides/stack.md) | Backend, web, native apps, bot, persistence, cost, and the repository tree |
| [Conventions](../guides/conventions.md) | Domain language, tests, git, code-generation rules, and the definition of done |
| [Documentation standards](../guides/documentation.md) | ADR shape, required diagrams, and the rule for updating docs in the same pull request |
| [Security](../guides/security.md) | OTP, JWT, phone storage, rate limits, HTTPS, validation, and CORS |
| [Localisation](../guides/localisation.md) | Launch locales, city aliases, phone numbers, dates, and currency |
| [Roadmap](../guides/roadmap.md) | Phases 0–7 and open questions #1–#10 |
| [Onboarding](../guides/onboarding.md) | Windows, Ubuntu on WSL, Docker Engine, and the Dev Container, including tests |
| [Local development](../guides/local-development.md) | PostgreSQL host names, pgAdmin, ports, and the API log line for the OTP |
| [Deployment](../guides/deployment.md) | What Compose runs today, and the hosting choices that are still open |

## API

| Doc | What it covers |
| --- | --- |
| [API note](../api/README.md) | The `/api/v1` routes that exist, with the success and error shapes |

## Design

| Doc | What it covers |
| --- | --- |
| [Design tokens](../design/tokens.md) | Parcel Pine colors, type, spacing, radius, motion, Folded Pin, and how to regenerate the web CSS |

## Other docs next to the code

| Doc | What it covers |
| --- | --- |
| [Web app](../../src/sendify-web/README.md) | How to run the Vite app, sign in, and switch language |
| [Reqnroll features](../../tests/Sendify.Application.Tests/Features/README.md) | The feature files `dotnet test` runs |
| [Web end-to-end tests](../../tests/Sendify.E2E.Tests/README.md) | Playwright lives in `src/sendify-web/e2e` and runs with `npm run test:e2e` |

## Open, so there is no ADR yet

These stay open. Do not close them by writing an ADR that picks an answer.

| Topic | Where it is tracked |
| --- | --- |
| Database host (Supabase, Railway, or self-hosted) | Open Question #1 |
| OTP SMS provider | Open Question #2 |
| Parcel photos | Open Question #3 |
| Monetisation after launch | Open Question #4 |
| GDPR and data residency | Open Question #5 |
| App Store and Play Store accounts | Open Question #6 |
| Native-speaker review of translations other than English | Open Question #7 |
| A Polish UI locale (`pl`). Poland is already a phone country | Open Question #8 |
| Whether `Asia/Baku` stays the default timezone | Open Question #9 |
| Whether AZN, USD, EUR, and RUB stay the accepted currencies | Open Question #10 |

The questions themselves are in [roadmap](../guides/roadmap.md) (§15).
