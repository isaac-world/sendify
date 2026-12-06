# Technical stack and repository layout

This page holds the technical stack and the repository tree from `AGENTS.md` (§§5 and 6). The short form is in [`AGENTS.md`](../../AGENTS.md). Architecture decisions are [ADR 0003](../architecture/adr-0003-dotnet-clean-architecture.md) and [ADR 0004](../architecture/adr-0004-web-then-bot-then-native.md). Hosting that is still open is in [deployment](deployment.md).

## 5. Technical Stack

### 5.1 Backend

- **Language / Framework:** C# · ASP.NET Core · .NET 10 (LTS)
- **Architecture:** Clean Architecture (Domain → Application → Infrastructure → API layers)
- **API style:** RESTful JSON; versioned under `/api/v1/`
- **Auth:** ASP.NET Core Identity (not used yet, revisit later: auth is custom JWT + phone OTP) + custom OTP flow; JWT + Refresh tokens
- **Background jobs:** Hangfire is not referenced, and no background job runs. Revisit when trip expiry or notifications need scheduled work. The application database stays PostgreSQL (see [ADR 0002](../architecture/adr-0002-postgresql.md)).
- **Real-time (future):** SignalR for live match notifications

### 5.2 Frontend — Web (v1)

- **This web app is v1.** The native Android and iOS apps are not part of v1 (see §5.3 and Phase 5).
- **Framework:** React + TypeScript
- **Styling:** Tailwind CSS
- **State:** Zustand (lightweight, no boilerplate)
- **Routing:** React Router v6
- **API client:** TanStack Query (React Query)
- **Build tool:** Vite

### 5.3 Frontend — Mobile (iOS & Android) — after v1

- **Not part of v1.** These two native apps follow later (Phase 5), after the Telegram bot (Phase 4). The launch is not limited to Azerbaijan. v1 remains the web app.
- **Two native apps** — no cross-platform framework; native look, feel and platform APIs on each OS
  - **Android:** Kotlin + Jetpack Compose
  - **iOS:** Swift + SwiftUI
- Both apps consume the same REST API (`/api/v1/`); request/response models mirror the `Sendify.Shared` DTOs (the NuGet package is C#-only, so each app keeps its own Kotlin / Swift models)
- Deeplink handling for contact channels built-in

### 5.4 Telegram Bot

- **Library:** Telegram.Bot (C#)
- Hosted as a hosted service inside the backend solution
- Supports: registration, posting trips, posting send requests, viewing matches
- Webhook-based (no polling in prod)
- Planned in Phase 4, before native mobile (Phase 5). The launch is not limited to Azerbaijan. v1 remains the web app; this order does not pull mobile into v1.

### 5.5 Persistence (recommended, open to revision)

- **Primary DB:** PostgreSQL (free tier: Supabase or Railway at MVP)
- **ORM:** Entity Framework Core with code-first migrations
- **Cache:** None at MVP; add Redis if query times degrade
- **File storage:** None at MVP (no parcel photos required initially)

### 5.6 Cost Philosophy

Every infrastructure choice must have a **free tier** or near-zero cost path at MVP. Before suggesting any paid service, state its free-tier limits and the point at which cost kicks in.

Stay on generous free tiers for as long as they are enough, including production. Move to paid hosting only when usage or limits require it. The product is free for users at launch; the future monetisation model remains Open Question #4.

---

## 6. Repository Structure

```
sendify/
├── .github/
│   ├── workflows/          # CI/CD pipelines
│   └── ISSUE_TEMPLATE/
├── docs/
│   ├── architecture/       # Mermaid diagrams, ADRs
│   ├── api/                # OpenAPI specs, endpoint docs
│   └── guides/             # Dev setup, deployment, runbooks
├── src/
│   ├── Sendify.Domain/             # Entities, value objects, domain events
│   ├── Sendify.Application/        # Use cases, interfaces, BDD specs
│   ├── Sendify.Infrastructure/     # EF Core, external services, OTP provider
│   ├── Sendify.Api/                # ASP.NET Core Web API
│   ├── Sendify.Bot/                # Telegram bot hosted service
│   ├── Sendify.Shared/             # Shared DTOs / contracts (NuGet publishable)
│   ├── sendify-web/                # React web app
│   ├── sendify-android/            # Native Android app (Kotlin + Jetpack Compose)
│   └── sendify-ios/                # Native iOS app (Swift + SwiftUI)
├── tests/
│   ├── Sendify.Domain.Tests/
│   ├── Sendify.Application.Tests/
│   ├── Sendify.Api.Tests/          # Integration tests
│   └── Sendify.E2E.Tests/          # Playwright (web); native mobile UI tests live in each app project
├── .editorconfig
├── .gitignore
├── docker-compose.yml              # Local dev environment
├── docker-compose.override.yml
└── README.md
```

