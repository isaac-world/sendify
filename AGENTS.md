# Sendify — Project Instructions

> This file governs how the AI assistant behaves across the entire Sendify project. Read it fully before making any suggestion, generating any code, or proposing any architecture decision.

---

## 1. Project Overview

**Sendify** is a peer-to-peer parcel-delivery matchmaking platform. It connects **Senders** (people who need to ship a parcel) with **Travelers** (people already making a trip who have spare carrying capacity). The platform does **not** handle payments or logistics — it only facilitates the match and hands off communication to existing channels. The app is free for users at launch. Any later monetisation model (ads, premium features, a transaction fee, or another option) will be decided later; Open Question #4 stays open.

### Core value proposition

- Zero courier fees for senders (negotiated directly with travelers)
- Extra income / goodwill for travelers
- Community-driven, low-cost, volunteer-friendly infrastructure

---

## 2. Roles & Dual-Mode Users

A single registered account can act as **both** a Sender and a Traveler simultaneously. The UI must make role-switching effortless and always make it obvious which mode the user is currently operating in.

|Role|Primary action|Dashboard shows|
|---|---|---|
|**Traveler**|Post a trip (route, date, capacity, price)|Matching sender requests|
|**Sender**|Post a send request (route, deadline, parcel details)|Matching traveler trips|

---

## 3. Domain Language (Ubiquitous Language)

Always use these exact terms in code, tests, docs, and conversations:

|Term|Meaning|
|---|---|
|`Trip`|A traveler's posted journey|
|`SendRequest`|A sender's posted parcel need|
|`Match`|A pairing of a Trip and a SendRequest that satisfies routing/date/weight constraints|
|`Contact`|The act of a sender initiating communication with a traveler|
|`ContactChannel`|One of: SMS, Call, WhatsApp, Telegram, Email|
|`Traveler`|User acting in traveler mode|
|`Sender`|User acting in sender mode|
|`ParcelType`|Category of item (e.g. Documents, Electronics, Clothing, Food, Fragile)|
|`TripStatus`|`Active`, `Occupied`, or `Cancelled`|
|`SendRequestStatus`|`Open`, `Matched`, or `Closed`|

---

## 4. Functional Requirements

### 4.1 Registration & Auth

- Mobile number is the primary identity (OTP-based verification)
- The same OTP send and verify endpoints serve a new number and an existing number. Send does not reveal which one it is. Verify creates the user when the number is new, and signs in the existing user otherwise. Both receive new access and refresh tokens
- No password required at MVP; add social login later
- JWT-based session tokens; refresh token rotation

### 4.2 Trip Posting (Traveler)

Required fields:

- Departure location (city/country)
- Destination location (city/country)
- Travel date (single date at MVP)
- Accepted parcel types (multi-select from `ParcelType`)
- Max weight the traveler can carry (kg)
- Asking price (currency + amount, or "negotiable")
- Contact channels the traveler is reachable on

Optional:

- Notes / restrictions

### 4.3 Send Request Posting (Sender)

Required fields:

- From location
- To location
- Latest delivery deadline (date)
- Parcel type
- Parcel weight (kg)

Optional:

- Parcel dimensions
- Notes

### 4.4 Matching Logic

A Trip matches a SendRequest when **all** of the following are true:

1. Trip departure city == SendRequest from city (case-insensitive, normalised)
2. Trip destination city == SendRequest to city
3. Trip travel date <= SendRequest deadline
4. Trip accepted parcel types includes SendRequest parcel type
5. Trip max weight >= SendRequest weight
6. `TripStatus == Active`
7. `SendRequestStatus == Open`

Matching is **bidirectional**: both dashboards query the same logic.

### 4.5 Contact Flow

1. Sender clicks **Contact** on a matching trip card
2. System displays the traveler's available `ContactChannel` list
3. Each channel deeplinks to the appropriate native app or protocol (e.g. `https://wa.me/...`, `tel:...`, `mailto:...`, `https://t.me/...`)
4. System logs a `ContactEvent` (sender id, traveler id, trip id, send-request id, channel chosen, timestamp) — no PII beyond what's already stored

### 4.6 Trip Deactivation (Traveler)

- Traveler can toggle `TripStatus` between `Active` and `Occupied` with a single tap
- When `Occupied`, the trip is hidden from all sender dashboards
- An `Occupied` trip can return to `Active`
- A traveler can set the status to `Cancelled`. `Cancelled` does not transition back to `Active` or `Occupied`
- The expiry instant is stored on the trip as `expires_at`: 24 hours after the travel date ends in `Asia/Baku` (UTC+4, no daylight saving). The clock does not change the stored status. Match listings and contact reject a trip past `expires_at`

---

## 5. Technical Stack

### 5.1 Backend

- **Language / Framework:** C# · ASP.NET Core · .NET 10 (LTS)
- **Architecture:** Clean Architecture (Domain → Application → Infrastructure → API layers)
- **API style:** RESTful JSON; versioned under `/api/v1/`
- **Auth:** ASP.NET Core Identity (not used yet, revisit later: auth is custom JWT + phone OTP) + custom OTP flow; JWT + Refresh tokens
- **Background jobs:** Hangfire is not referenced, and no background job runs. Revisit when trip expiry or notifications need scheduled work. The application database stays PostgreSQL (see [ADR 0002](docs/architecture/adr-0002-postgresql.md)).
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

---

## 7. BDD & Testing Standards

### 7.1 BDD Approach

- Use **Reqnroll** (C#) for business and domain behaviour specs. Reqnroll is the current Cucumber-style BDD framework for .NET. It runs on xUnit, which this project already uses.
- Reqnroll and Playwright are different layers. Reqnroll covers business and domain behaviour with Gherkin `.feature` files written before implementation. Playwright + TypeScript covers web end-to-end tests (§7.4). Keep both. Do not replace either tool with the other.
- Feature files live in `tests/Sendify.Application.Tests/Features/`
- Every use case must have at least one `.feature` file before implementation begins
- Follow the **Given / When / Then** format strictly; no "And" chains longer than 3 steps

Example feature file skeleton:

```gherkin
Feature: Matching trips to send requests

  Scenario: Traveler trip matches sender request on same route and date
    Given a traveler has posted a trip from "Tbilisi" to "Istanbul" on "2025-06-15"
    And the trip accepts "Documents" up to 5 kg at 20 GEL
    And a sender has posted a request from "Tbilisi" to "Istanbul" by "2025-06-20"
    And the request is for "Documents" weighing 2 kg
    When the matching engine runs
    Then the trip appears in the sender's dashboard
    And the send request appears in the traveler's dashboard
```

### 7.2 Unit Tests

- **Framework:** xUnit
- **Mocking:** NSubstitute
- **Assertion:** FluentAssertions
- Target: Domain layer 100% coverage; Application layer ≥ 90%

### 7.3 Integration Tests

- Use `WebApplicationFactory<Program>` with a real PostgreSQL test container (`Testcontainers.PostgreSQL`)
- Every API endpoint must have at least one happy-path and one error-path integration test

### 7.4 E2E Tests

- Web: Playwright + TypeScript. This is the web end-to-end layer only. It does not replace Reqnroll domain specs, and Reqnroll does not replace Playwright.
- Mobile: Compose UI Test / Espresso (Android) and XCUITest (iOS), or Appium (decided per platform capacity)
- E2E tests are planned for the `main` branch pipeline, not for pull requests. No Playwright tests and no Playwright workflow are in the repository yet

### 7.5 Test Naming Convention

```
MethodName_StateUnderTest_ExpectedBehavior
// e.g.
Match_WhenTripWeightLessThanParcel_ReturnsNoMatch
```

---

## 8. Documentation Standards

- Docs live in `/docs/` as Markdown (`.md`).
- [docs/architecture/README.md](docs/architecture/README.md) is the index. It lists every doc in the repository, each with a one-line description. A pull request that adds, removes, or renames a doc updates that index in the same pull request.
- Every real decision is an ADR: `docs/architecture/adr-NNNN-title.md`. The number is four digits. The title is kebab-case. Each ADR has these sections: Status, Date, Context, Decision, Alternatives considered, Consequences.
- A pull request that changes a decision, a setup step, or the data model adds or updates the matching ADR or guide in the same pull request, and keeps the index current. A setup change updates the guide under `docs/guides/`. A data-model change updates the ERD and the ADR that owns that model.
- Diagrams use **Mermaid** inside Markdown. No image files for diagrams.
- How-to docs live in `docs/guides/`: local development, onboarding, and deployment.

### Required diagrams (create before coding begins)

1. **System Context** (C4 Level 1) — `docs/architecture/c4-context.md`
2. **Container Diagram** (C4 Level 2) — `docs/architecture/c4-containers.md`
3. **Entity-Relationship Diagram** — `docs/architecture/erd.md`
4. **Matching Algorithm Flowchart** — `docs/architecture/matching-flow.md`
5. **User Journey — Sender contacts Traveler** — `docs/architecture/user-journey-contact.md`
6. **CI/CD Pipeline Diagram** — `docs/architecture/cicd-pipeline.md`

### Mermaid example (ERD starter)

```mermaid
erDiagram
    USER {
        uuid id PK
        string phoneNumber
        string displayName
        datetime createdAt
    }
    TRIP {
        uuid id PK
        uuid travelerId FK
        string fromCity
        string toCity
        date travelDate
        decimal maxWeightKg
        decimal price
        string currency
        string status
    }
    SEND_REQUEST {
        uuid id PK
        uuid senderId FK
        string fromCity
        string toCity
        date deadline
        string parcelType
        decimal weightKg
        string status
    }
    CONTACT_EVENT {
        uuid id PK
        uuid senderId FK
        uuid travelerId FK
        uuid tripId FK
        uuid sendRequestId FK
        string channel
        datetime occurredAt
    }
    USER ||--o{ TRIP : "posts as traveler"
    USER ||--o{ SEND_REQUEST : "posts as sender"
    USER ||--o{ CONTACT_EVENT : "initiates"
```

`USER.phoneNumber` in this starter diagram is the encrypted E.164 value (see §13 and §14.5).

---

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

That block is the target pipeline. The workflow in the repository today is `.github/workflows/pr.yml`, and it runs only on pull requests to `main`. Reqnroll runs inside the `backend tests` job on that pull request. There is no Playwright job and no deploy job yet. Details are in `docs/architecture/cicd-pipeline.md`.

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

## 10. Git & Branching Strategy

### Branch model: **GitHub Flow** (simple, suits small team)

```
main          ← always deployable
feature/xxx   ← one branch per feature/fix, short-lived
```

### Commit message format (Conventional Commits)

```
<type>(<scope>): <short description>

Types: feat | fix | docs | test | refactor | chore | ci
Scope: domain | api | web | mobile | bot | infra | matching

Examples:
feat(matching): implement route-based trip matching algorithm
test(api): add integration tests for POST /trips
docs(arch): add C4 container diagram
```

### PR Rules

- PRs must reference an issue (`Closes #N`)
- All CI checks must be green before merge
- Request review when a reviewer is available. Review is encouraged.
- A second human approval is not a hard blocker. The repo owner may merge without a second reviewer when no reviewer is available.
- Squash merge to keep `main` history clean

---

## 11. Zero-to-Production Roadmap

Build in phase order. Do not skip a phase that the release you are shipping depends on.

**Release sequence.** The web app is **v1**. The launch is not limited to Azerbaijan. Phase 4 (Telegram bot) stays before Phase 5 (native mobile), so the Android and iOS apps are not part of v1 and are not a v1 blocker. Those two native apps — Android (Kotlin / Jetpack Compose) and iOS (Swift / SwiftUI) — follow later. Phases 6 and 7 take v1 (the web app) to staging and production without waiting on Phase 5. The bot stays in the first-release sequence, ahead of mobile. Week labels below are planning estimates; they do not put mobile inside v1.

### Phase 0 — Foundation (Week 1)

- [x] GitHub org and repository already exist: private `isaac-world/sendify`. No new org or repo is needed.
- [ ] Set up branch protection on `main`: require green CI before merge, and do not require a second reviewer (the repo owner may merge when no reviewer is available)
- [ ] Initialise solution structure per Section 6
- [x] Write all required architecture docs + Mermaid diagrams
- [x] Set up `docker-compose.yml` for local PostgreSQL
- [x] Configure `.editorconfig`, `.gitignore`, `global.json`
- [x] GitHub Actions: pull-request workflow `.github/workflows/pr.yml` with jobs `backend build and lint`, `backend tests`, and `web lint and build`

### Phase 1 — Domain & Core BDD (Week 2)

- [x] Implement domain entities: `User`, `Trip`, `SendRequest`, `ContactEvent`
- [x] Reqnroll feature files for the core scenarios are in `tests/Sendify.Application.Tests/Features/`
- [ ] Implement matching domain logic with 100% unit test coverage
- [x] EF Core migrations for initial schema

### Phase 2 — API MVP (Weeks 3–4)

- [x] OTP send and verify (`POST /api/v1/auth/otp/send`, `/verify`) for a new or existing phone, plus `POST /api/v1/auth/refresh` and `POST /api/v1/auth/logout`
- [x] Trip create, public read, and owner status change. No list-all, field update, or delete route
- [x] Send request create, public read, and owner close. No list-all, field update, or delete route
- [x] Matches endpoint (`GET /api/v1/trips/{id}/matches`, `GET /api/v1/send-requests/{id}/matches`)
- [x] Contact event logging endpoint
- [x] Trip status toggle endpoint
- [x] Integration tests for all endpoints
- [x] OpenAPI / Swagger docs auto-generated

### Phase 3 — Web Frontend MVP (Weeks 5–6)

The web app shipped in this phase is v1.

- [x] Auth screens (phone entry → OTP → onboarding)
- [ ] Traveler dashboard + trip posting form
- [ ] Sender dashboard + send request form
- [ ] Match cards with Contact button + channel sheet
- [ ] Trip active/occupied toggle
- [ ] Playwright E2E tests for critical paths

### Phase 4 — Telegram Bot (Week 7)

This phase stays before native mobile (Phase 5). The launch is not limited to Azerbaijan. v1 remains the web app.

- [ ] Bot registration flow
- [ ] Post trip via bot
- [ ] Post send request via bot
- [ ] View matches via bot
- [ ] Webhook setup + deployment

### Phase 5 — Mobile (Weeks 8–10)

- [ ] Android project scaffold (Kotlin + Jetpack Compose) in `src/sendify-android/`
- [ ] iOS project scaffold (Swift + SwiftUI) in `src/sendify-ios/`
- [ ] Port all web screens to the native Android and iOS apps
- [ ] Deeplink handling for contact channels
- [ ] iOS + Android local testing

> Phase 5 is after v1. v1 is the web app. Android (Kotlin + Jetpack Compose) and iOS (Swift + SwiftUI) are two native codebases, so this phase may need more time than one shared mobile codebase would. It starts only after the web MVP (Phase 3) and the Telegram bot (Phase 4). These apps are not part of v1.

### Phase 6 — Staging Deployment (Week 11)

- [ ] Staging project on a free tier (Railway, Render, or equivalent)
- [ ] Full CI/CD pipeline with staging deploy
- [ ] Smoke tests against staging
- [ ] Manual QA sign-off

#### Legal deliverables (required before public launch)

Complete this checklist before Phase 7. These are pre-launch deliverables. They do not close Open Question #5 (GDPR / data-residency), which stays open. Food is already a `ParcelType`, so prohibited-items guidance and liability for what travelers carry belong in this list.

- [ ] Terms of service
- [ ] Privacy policy
- [ ] GDPR work (privacy obligations and data residency). Open Question #5 stays open.
- [ ] Prohibited-items guidance (including Food)
- [ ] Customs guidance
- [ ] Liability terms for what travelers carry (including Food and other parcel types)

### Phase 7 — Production Release v1.0 (Week 12)

v1.0 is the web app. Native Android and iOS apps are not in this release. Tag `v1.0.0` only after the Phase 6 legal deliverables are complete. Use a free tier unless usage or limits already require paid hosting.

- [ ] Phase 6 legal deliverables complete (terms of service, privacy policy, GDPR work, prohibited items, customs guidance, traveler-carry liability)
- [ ] Production environment on a free tier, unless usage or limits already require a paid host
- [ ] DNS + TLS setup
- [ ] Tag `v1.0.0` → trigger prod deploy of the web app
- [ ] Monitor error rates for 48 h

---

## 12. Code Generation Rules

When generating any code for this project:

1. **Always follow Clean Architecture layer boundaries.** Domain never references Infrastructure. Application never references API.
2. **Domain entities are pure C# — no EF Core attributes on domain models.** Use EF configuration classes in Infrastructure.
3. **Use records for value objects**, classes for entities, and sealed classes where inheritance is not expected.
4. **Every public method on Application use-case handlers must have XML doc comments.**
5. **No magic strings.** Use constants, enums, or strongly-typed IDs.
6. **Use `Result<T>` / `OneOf` pattern** for use-case outcomes instead of throwing exceptions for business rule violations.
7. **React components:** functional only, no class components. Co-locate styles in the component file using Tailwind. Extract to a custom hook if a component has more than one `useEffect`.
8. **Native mobile screens** (Jetpack Compose on Android, SwiftUI on iOS) mirror the web screens in structure; share no UI code, and keep request/response models aligned with the `Sendify.Shared` DTOs.
9. **All DB queries go through repositories defined in Application and implemented in Infrastructure.**
10. **Never expose internal entity IDs as sequential integers.** Use UUIDs everywhere.

---

## 13. Security Baseline

- OTP codes expire in 5 minutes; max 3 attempts per session
- JWT access tokens expire in 15 minutes; refresh tokens in 30 days
- All endpoints except `/auth/*` require a valid JWT
- Phone numbers are stored encrypted at rest (the normalised E.164 value) so the real number can be used for OTP and contact deeplinks. A one-way hash is not sufficient for those flows. The UI shows only the last 4 digits.
- OTP send returns the same response for a new number and an existing number. It does not reveal whether the phone is registered
- Rate limiting on OTP send: max 3 requests per phone per hour
- HTTPS enforced in all environments except `localhost`
- Input validation via FluentValidation on all API request DTOs
- CORS restricted to known frontend origins

---

## 14. Localisation & Internationalisation

### 14.1 Supported Locales at v1

The launch is not limited to Azerbaijan. The web app reads the browser or system language list and uses the first supported locale. English is the fallback when none match. Translations other than English still need a native-speaker review before launch (Open Question #7).

|Locale code|Language|Script|Direction|Priority|
|---|---|---|---|---|
|`en`|English|Latin|LTR|Fallback when no supported language matches|
|`az`|Azerbaijani|Latin (modern standard)|LTR|Launch locale|
|`ru`|Russian|Cyrillic|LTR|Launch locale|
|`uk`|Ukrainian|Cyrillic|LTR|Launch locale|
|`ka`|Georgian|Mkhedruli|LTR|Launch locale|
|`tr`|Turkish|Latin|LTR|Launch locale|
|`uz`|Uzbek|Latin|LTR|Launch locale|
|`tk`|Turkmen|Latin|LTR|Launch locale|
|`kk`|Kazakh|Cyrillic|LTR|Launch locale|

- **No RTL support required** at v1 (these locales are LTR).
- Azerbaijani **Cyrillic script is out of scope**; Latin only. Uzbek is Latin. Kazakh is Cyrillic.
- On the first visit, match the first supported language in the browser language list. A saved choice wins on later visits. Fall back to `en` only when the saved choice and the browser list have no supported language. Do not prefer Azerbaijani over the browser language.
- Users can override the locale in their profile settings at any time.
- All locale codes must conform to **BCP 47** (`en`, `en-US`, `az`, `az-AZ`, `ru`, `ru-RU`, `uk`, `uk-UA`, `ka`, `ka-GE`, `tr`, `tr-TR`, `uz`, `uz-UZ`, `tk`, `tk-TM`, `kk`, `kk-KZ`).

### 14.2 String Externalisation

**Backend (C#)**

- Use `IStringLocalizer<T>` and `IStringLocalizerFactory` throughout Application and API layers.
- Resource files: `Resources/` folder per project, named `{ClassName}.az.resx`, `{ClassName}.ru.resx` (English is the neutral/fallback, no suffix). Web catalogs exist for every launch locale. Backend `DomainErrors` resources are still English, Azerbaijani, and Russian.
- Never hardcode user-facing strings anywhere in C# code — not in exception messages, validation errors, or API responses.
- Validation error messages from FluentValidation must also be localised.

**Web (React)**

- Library: `i18next` + `react-i18next` + `i18next-browser-languagedetector`
- Translation files: `public/locales/{lang}/translation.json` for `en`, `az`, `ru`, `uk`, `ka`, `tr`, `uz`, `tk`, and `kk` (one file per language at MVP; split by namespace if file exceeds 300 keys)
- Use the `t('key')` hook exclusively; no string literals in JSX.
- Run `i18next-scanner` as a pre-commit hook to catch missing keys. That hook is not installed. Today `npm run lint` in `src/sendify-web` runs `scripts/check-locales.mjs`, and the web CI job fails when an English key is missing from another launch locale.

**Mobile — Android (Kotlin + Jetpack Compose)**

- Use Android string resources for every launch locale: `res/values/strings.xml` (English, fallback), plus `values-az`, `values-ru`, `values-uk`, `values-ka`, `values-tr`, `values-uz`, `values-tk`, and `values-kk`. Uzbek is Latin. Kazakh is Cyrillic.
- Read strings with `stringResource(R.string.key)` in composables; no string literals in UI code.
- Follow the device locale on first launch; apply the user's profile override via per-app language preferences (`AppCompatDelegate.setApplicationLocales`).

**Mobile — iOS (Swift + SwiftUI)**

- Use a String Catalog (`Localizable.xcstrings`) with `en` (development language / fallback) and the other launch locales: `az`, `ru`, `uk`, `ka`, `tr`, `uz` (Latin), `tk`, and `kk` (Cyrillic).
- Use `Text("key")` / `String(localized:)`; no hardcoded user-facing strings.
- Follow `Locale.current` on first launch; apply the user's profile override in-app.

**Telegram Bot**

- Detect language from Telegram's `LanguageCode` field on the `User` object. Use the first supported launch locale (`az`, `en`, `ru`, `uk`, `ka`, `tr`, `uz`, `tk`, `kk`). English is the fallback.
- Same `IStringLocalizer` backend infrastructure — bot is a hosted service in the same solution.

### 14.3 Azerbaijani-Specific Considerations

**Alphabet & special characters** Azerbaijani Latin uses characters outside standard ASCII. These must be handled correctly everywhere:

|Character|Name|Note|
|---|---|---|
|`Ə` / `ə`|Schwa|Very common; must not be stripped or replaced with `e`|
|`İ` / `ı`|Dotted / dotless I|`İ` is uppercase of `i`; `ı` is a separate letter — critical for case conversion|
|`Ö` / `ö`|O-umlaut|Shared with Turkish/German|
|`Ü` / `ü`|U-umlaut|Shared with Turkish/German|
|`Ğ` / `ğ`|Soft G||
|`Ç` / `ç`|C-cedilla||
|`Ş` / `ş`|S-cedilla||

Rules:

- **Never use `String.ToUpper()` / `ToLower()` without a culture argument** in any code that may touch Azerbaijani text. Always pass `new CultureInfo("az-AZ")` or `new CultureInfo("az-Latn-AZ")`.
- Database collation for city name columns: `az-Latn-AZ-x-icu` (PostgreSQL with ICU). Do not use the default `C` or `en-US` collation on these columns.
- Font: ensure the web and mobile apps load a font that includes the full Azerbaijani Latin character set (e.g. Inter, Roboto, or Noto Sans all qualify).

### 14.4 City Name Normalisation (Critical for Matching)

The matching algorithm does a string equality check on `fromCity` and `toCity`. Without normalisation, "Baku", "Bakı", "BAKU", and "bakı" will all fail to match each other.

**Normalisation pipeline (apply on write, before storing to DB):**

1. Trim leading/trailing whitespace
2. Collapse internal whitespace to single space
3. Apply title case using `az-AZ` culture (so `bakı` → `Bakı`, not `BakI`)
4. Store the normalised form; also store a **search key** that is NFD-normalised + diacritics stripped for fuzzy fallback only

**City name aliases table** — maintain a `CityAlias` table in the DB:

|canonical|alias|
|---|---|
|`Bakı`|`Baku`|
|`Bakı`|`Баку`|
|`Gəncə`|`Ganja`|
|`Gəncə`|`Gence`|
|`Sumqayıt`|`Sumgait`|
|`Lənkəran`|`Lankaran`|
|`Naxçıvan`|`Nakhchivan`|

The matching engine resolves both `fromCity` and `toCity` through the alias table before comparing. Expand this table collaboratively; it is a first-class piece of domain data, not a dev detail.

### 14.5 Phone Numbers

Phone sign-up is not limited to +994. The person enters a national number for a selected country. The client and the API send and store that number as **E.164**.

The web phone picker offers:

|Country|Region|Calling code|
|---|---|---|
|Azerbaijan|`AZ`|+994|
|Georgia|`GE`|+995|
|Kazakhstan|`KZ`|+7|
|Poland|`PL`|+48|
|Russia|`RU`|+7|
|Turkey|`TR`|+90|
|Turkmenistan|`TM`|+993|
|Ukraine|`UA`|+380|
|Uzbekistan|`UZ`|+998|

Poland is included with the countries that match the launch languages. English has no single country. A supported browser region selects the country; otherwise the UI language does. The screen sends E.164 for the selected country. `PhoneNumber.Parse` on the API accepts any valid libphonenumber value, including a number the picker does not offer.

Azerbaijan mobile numbers use the national prefixes 050, 051, 055, 060, 070, 077, and 099. An Azerbaijan number in E.164 is `+994XXXXXXXXX`. Other countries use their own national format through libphonenumber.

- Store that E.164 value **encrypted at rest**. OTP and contact deeplinks (WhatsApp, Telegram, SMS, Call, Email) need the real number, so the stored value must be reversible. A one-way hash cannot be decrypted and would break those flows.
- Show only the last 4 digits in the UI.
- Use `libphonenumber-csharp` (backend) and `libphonenumber-js` (web/React) for parsing, validation, and formatting
- Send OTP SMS to the decrypted E.164 number, and build contact deeplinks from that same value

### 14.6 Date, Time & Calendar

- **Storage:** always UTC (`DateTimeOffset` in C#, `timestamptz` in PostgreSQL)
- **Display timezone:** `Asia/Baku` (UTC+4, no DST) as the default for Azerbaijani users
- Allow users to override timezone in profile settings
- **Date format by locale:**
    - `az`: `dd.MM.yyyy` (e.g. `15.06.2025`)
    - `ru`: `dd.MM.yyyy`
    - `en`: `MM/dd/yyyy` (or `yyyy-MM-dd` in dense UI contexts)
- Use `Intl.DateTimeFormat` on the frontend; `CultureInfo`-aware formatting on the backend

### 14.7 Currency

- Primary currency: **AZN** (Azerbaijani Manat, symbol `₼`)
- Also accept: **USD**, **EUR**, **RUB** (traveler sets their preferred currency per trip)
- Store as `decimal(18,2)` + ISO 4217 code string in DB
- Display formatting: `₼ 20.00`, `$ 12.50` — client-side only, never format on the backend
- Do not perform currency conversion at MVP; display the traveler's stated currency as-is

### 14.8 Translation Workflow

- Source of truth language: **English** (all new strings added in English first)
- Translation memory tool: **Tolgee** (free self-hosted) or **Weblate** — pick one and add to Phase 0 setup
- `.resx` and `translation.json` files are auto-exported from the translation tool; do not edit them manually in PRs
- Add a CI check that fails the build if any translation key present in `en` is missing from another supported web locale

### 14.9 Content & UX Notes

- All marketing copy, onboarding text, and error messages must be reviewed by a native speaker of each launch language other than English before v1 launch. Open Question #7 tracks that review. English is the source language.
- Avoid idioms in English source strings — keep them literal so translation is unambiguous
- Right-to-left layout is **not** required at v1 but the CSS must not hard-code `left`/`right` directional properties — use logical properties (`margin-inline-start`, `padding-inline-end`) from day one so RTL can be added later without a rewrite

---

## 15. Open Questions (track in GitHub Issues)

|#|Question|Owner|Status|
|---|---|---|---|
|1|Final persistence choice (Supabase vs Railway vs self-hosted)|Team|Open|
|2|OTP provider (Twilio vs AWS SNS vs free Telegram OTP)|Team|Open|
|3|Whether to support parcel photos in v1|Product|Open|
|4|Monetisation model (ads, premium features, transaction fee)|Product|Open|
|5|GDPR / data-residency requirements (pre-launch legal deliverables are listed in Phase 6; this question stays open)|Legal|Open|
|6|App Store / Play Store account setup timeline|Team|Open|
|7|Native-speaker review, before launch, of every translation other than English (`az`, `ru`, `uk`, `ka`, `tr`, `uz` Latin, `tk`, `kk` Cyrillic)|Product|Open|
|8|Whether to add a Polish (`pl`) UI locale. Poland is already a phone country (`+48`). There is no `pl` catalog|Product|Open|
|9|Whether `Asia/Baku` stays the default timezone. New users are stored with that value. §14.6 says a person can override it. No profile route does that yet|Product|Open|
|10|Whether AZN stays the primary currency, and whether USD, EUR, and RUB stay the other accepted codes. The code accepts those four and does not convert them|Product|Open|

---

## 16. Definition of Done

A feature is **Done** when:

- [ ] BDD feature file written and all scenarios pass
- [ ] Unit tests written and passing (coverage targets met)
- [ ] Integration / E2E tests written and passing
- [ ] Review requested when a reviewer is available; the repo owner may merge without a second reviewer when none is available
- [ ] CI checks green
- [ ] Documentation updated. A change to a decision, a setup step, or the data model includes the matching ADR or guide, and [docs/architecture/README.md](docs/architecture/README.md) is current
- [ ] No new compiler warnings introduced
- [ ] Deployed to staging and smoke-tested
- [ ] PR linked to issue and issue closed

---

_Last updated: November 2026. Updates to this file go through a pull request whenever architectural or plan decisions change._
