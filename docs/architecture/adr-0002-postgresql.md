# ADR 0002: PostgreSQL with EF Core

- Status: Accepted
- Date: 2026-11-11
- Pull requests: [#81](https://github.com/isaac-world/sendify/pull/81), [#84](https://github.com/isaac-world/sendify/pull/84)

## Context

Sendify stores users, trips, send requests, contact events, city aliases, OTP challenges, and refresh tokens. Matching compares city names with Azerbaijani Latin casing, so the database needs an ICU collation. The plan in `AGENTS.md` names PostgreSQL as the primary database and EF Core as the way to map it.

The first running database arrived with the Phase 0 Compose file.

## Decision

The application database is PostgreSQL, accessed with EF Core and `Npgsql.EntityFrameworkCore.PostgreSQL`.

- Local Compose uses `postgres:16.15-alpine`. API integration tests use the same image through Testcontainers.
- The initial migration is `20261111155411_InitialCreate`. City columns use the collation `az-Latn-AZ-x-icu`.
- Domain types have no EF Core attributes. Mapping lives in Infrastructure.
- In Development the API applies pending migrations on startup. Other environments do not. Apply those with `dotnet ef database update`.
- There is no second database and no cache.

Where that PostgreSQL runs in staging or production is Open Question #1 (Supabase, Railway, or self-hosted). This ADR does not pick a host.

## Alternatives considered

- A blockchain or blockchain-style database. The owner rejected it in favour of plain PostgreSQL, to keep costs and complexity low.
- Picking Supabase, Railway, or a self-hosted server in this decision. Left open on purpose. Open Question #1 stays open.
- Redis, or file storage for parcel photos. Not part of the current system. `AGENTS.md` allows Redis later if queries get slow. Parcel photos are Open Question #3.

## Consequences

- Developers need a PostgreSQL 16 server whose ICU data can create `az-Latn-AZ`. The pinned Alpine image is the one Compose and the tests use. The [README](../../README.md) says to switch that one database to Debian `postgres:16` if Alpine refuses the collation.
- A host change does not change the EF model. It does need a connection string and a place to run migrations outside Development.
- Backup, restore, and a production connection string are not written yet. See the [deployment guide](../guides/deployment.md).
