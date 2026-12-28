# Roadmap and open questions

This page holds the phase plan and the open questions from `AGENTS.md` (§§11 and 15). Week labels are planning estimates. v1 is the web app. The index of open topics is also in [docs/architecture/README.md](../architecture/README.md). §14.6 (timezone override) is in [localisation](localisation.md).

## 11. Zero-to-Production Roadmap

Build in phase order. Do not skip a phase that the release you are shipping depends on.

**Release sequence.** The web app is **v1**. The launch is not limited to Azerbaijan. Phase 4 (Telegram Mini App and bot) stays before Phase 5 (native mobile), so the Android and iOS apps are not part of v1 and are not a v1 blocker. Those two native apps — Android (Kotlin / Jetpack Compose) and iOS (Swift / SwiftUI) — follow later. Phases 6 and 7 take v1 (the web app) to staging and production without waiting on Phase 5. The Mini App and the bot stay in the first-release sequence, ahead of mobile. Week labels below are planning estimates; they do not put mobile inside v1.

### Phase 0 — Foundation (Week 1)

- [x] GitHub org and repository already exist: private `isaac-world/sendify`. No new org or repo is needed.
- [ ] Set up branch protection on `main`: require green CI before merge, and do not require a second reviewer (the repo owner may merge when no reviewer is available)
- [x] Initialise solution structure per Section 6
- [x] Write all required architecture docs + Mermaid diagrams
- [x] Set up `docker-compose.yml` for local PostgreSQL
- [x] Configure `.editorconfig`, `.gitignore`, `global.json`
- [x] GitHub Actions: pull-request workflow `.github/workflows/pr.yml` with jobs `backend build and lint`, `backend tests`, and `web lint and build`

### Phase 1 — Domain & Core BDD (Week 2)

- [x] Implement domain entities: `User`, `Trip`, `SendRequest`, `ContactEvent`
- [x] Reqnroll feature files for the core scenarios are in `tests/Sendify.Application.Tests/Features/`
- [x] Implement matching domain logic with 100% unit test coverage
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
- [x] Traveler dashboard + trip posting form
- [x] Sender dashboard + send request form
- [x] Match cards with Contact button + channel sheet
- [x] Trip active/occupied toggle
- [x] Playwright E2E tests for critical paths

### Phase 4 — Telegram Mini App & Bot (Week 7)

This phase stays before native mobile (Phase 5). The launch is not limited to Azerbaijan. v1 remains the web app. The Mini App wraps `src/sendify-web`. The bot lives in `src/Sendify.Bot` and calls `/api/v1/`. WhatsApp Flows and Meta Messenger are permanently skipped. Contact stays the off-platform `wa.me` and `t.me` deeplinks, with a logged `ContactEvent`. The decision is [ADR 0017](../architecture/adr-0017-telegram-mini-app-and-bot.md).

- [ ] Mini App shell: Telegram WebApp adapter, Parcel Pine theme sync, and safe-area layout
- [ ] Mini App `initData` HMAC-SHA256 verification, `auth_date` freshness check, and Sendify JWT session bridge
- [ ] Bot registration flow
- [ ] Post trip via bot
- [ ] Post send request via bot
- [ ] View matches via bot
- [ ] Webhook setup + deployment (long polling in Development; secret-token webhook in Production)

### Phase 5 — Mobile (Weeks 8–10)

- [ ] Android project scaffold (Kotlin + Jetpack Compose) in `src/sendify-android/`
- [ ] iOS project scaffold (Swift + SwiftUI) in `src/sendify-ios/`
- [ ] Port all web screens to the native Android and iOS apps
- [ ] Deeplink handling for contact channels
- [ ] iOS + Android local testing

> Phase 5 is after v1. v1 is the web app. Android (Kotlin + Jetpack Compose) and iOS (Swift + SwiftUI) are two native codebases, so this phase may need more time than one shared mobile codebase would. It starts only after the web MVP (Phase 3) and the Telegram Mini App and bot (Phase 4). These apps are not part of v1.

### Phase 6 — Staging (Week 11)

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

### Phase 7 — Production v1.0 (Week 12)

v1.0 is the web app. Native Android and iOS apps are not in this release. Tag `v1.0.0` only after the Phase 6 legal deliverables are complete. Use a free tier unless usage or limits already require paid hosting.

- [ ] Phase 6 legal deliverables complete (terms of service, privacy policy, GDPR work, prohibited items, customs guidance, traveler-carry liability)
- [ ] Production environment on a free tier, unless usage or limits already require a paid host
- [ ] DNS + TLS setup
- [ ] Tag `v1.0.0` → trigger prod deploy of the web app
- [ ] Monitor error rates for 48 h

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
