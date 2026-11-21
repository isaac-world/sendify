# ADR 0003: .NET 10, ASP.NET Core, and Clean Architecture

- Status: Accepted
- Date: 2026-11-11
- Pull requests: [#84](https://github.com/isaac-world/sendify/pull/84), [#90](https://github.com/isaac-world/sendify/pull/90)

## Context

The backend needs one language, one web framework, and clear rules about which project may reference which. The Phase 0 solution was created on .NET 10. Pull request #90 recorded .NET 10 LTS in `AGENTS.md`.

## Decision

The backend is C# on .NET 10 (LTS), ASP.NET Core for the HTTP API, and a Worker for the bot process.

`global.json` asks for SDK `10.0.404` or a later .NET 10 SDK (`rollForward` is `latestFeature`). Projects target `net10.0`. `Directory.Build.props` turns nullable on and treats warnings as errors.

Projects and references:

| Project | References |
| --- | --- |
| `Sendify.Domain` | `libphonenumber-csharp` only |
| `Sendify.Application` | Domain and Shared |
| `Sendify.Infrastructure` | Application and Domain |
| `Sendify.Api` | Infrastructure, Application, Domain, and Shared |
| `Sendify.Bot` | Infrastructure and Application |
| `Sendify.Shared` | Request and response contracts |

Domain does not reference Infrastructure. Application does not reference the API. Business failures use `Result` / `AppResult`. Identifiers are UUIDs.

The HTTP API is JSON under `/api/v1/`. The routes that exist today are listed in the [API note](../api/README.md).

## Alternatives considered

- ASP.NET Core Identity as the account system. Named in `AGENTS.md` and not used. Sign-in is the custom phone OTP flow in [ADR 0005](adr-0005-phone-otp-jwt.md).
- Hangfire for background work. Named in `AGENTS.md` and not referenced. No background job runs. Trip expiry is checked when matches and contact run. The stored trip status stays until a traveler changes it.

## Consequences

- New use cases go in Application. Persistence and cryptography stay in Infrastructure.
- A package that pulls the API into Application, or EF attributes onto a domain type, breaks this decision.
- SignalR for live match notifications is still a future item in `AGENTS.md`. It is not in the solution.
