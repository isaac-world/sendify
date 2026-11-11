# Sendify

Peer-to-peer parcel matchmaking. This repository currently contains the Phase 1 domain model, application use cases, and the initial PostgreSQL schema.

## Build and test

```bash
dotnet build Sendify.slnx
dotnet test Sendify.slnx
```

Reqnroll feature files live in `tests/Sendify.Application.Tests/Features/`. Domain unit tests live in `tests/Sendify.Domain.Tests/`.

The build uses ICU globalisation so Azerbaijani casing (`az-AZ`) is available. Do not set `InvariantGlobalization` to true.

## Local database

```bash
docker compose up -d postgres
dotnet tool restore
export SENDIFY_CONNECTION_STRING="Host=localhost;Port=5432;Database=sendify;Username=sendify;Password=sendify"
dotnet ef database update --project src/Sendify.Infrastructure --startup-project src/Sendify.Infrastructure
```

`dotnet ef` reads `SENDIFY_CONNECTION_STRING` from the design-time factory. The default is the compose database above.

Generate three 32-byte keys before a host process stores phones or signs tokens:

```bash
openssl rand -base64 32
```

Set them as `SENDIFY_PHONE_ENCRYPTION_KEY`, `SENDIFY_PHONE_LOOKUP_KEY`, and `SENDIFY_JWT_SIGNING_KEY` (see `.env.example`). Phone numbers are stored as AES-GCM ciphertext. A separate HMAC supports lookup. The last 4 digits are stored beside the ciphertext for display. A one-way hash is not the stored phone number.

City columns use the PostgreSQL collation `az-Latn-AZ-x-icu`, created by the initial migration. Use a PostgreSQL image with ICU, such as `postgres:16`.

## Phase 1 behaviour notes

- Trip status values are `Active`, `Occupied`, and `Cancelled`. Invalid transitions throw `InvalidTripStatusTransitionException`. Use-case handlers translate that into `Result` / `AppResult`.
- A trip expires 24 hours after the travel date ends in `Asia/Baku` (UTC+4, no daylight saving). The instant is stored on `trips.expires_at`. Matching still uses the seven conditions in `AGENTS.md` §4.4. Contact rejects an expired trip. A later job can hide expired trips from dashboards by reading `expires_at`.
- City names are trimmed, collapsed, and title-cased with `az-AZ` on write. Matching resolves both sides through `city_aliases` (Bakı/Baku, Gəncə/Ganja, and the other seeded aliases). Unknown names compare as their normalised text. Search keys are stored for a later fuzzy fallback and are not used as the match key.
- OTP codes expire after 5 minutes and lock after 3 wrong attempts. A phone can request at most 3 codes per hour. HTTP OTP routes are not in this phase.
- Access tokens last 15 minutes. Refresh tokens last 30 days and are stored as a SHA-256 hash. There is no refresh HTTP endpoint yet.
