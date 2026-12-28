# ADR 0017: Telegram Mini App and bot

- Status: Accepted
- Date: 2026-12-28
- Issues: [#107](https://github.com/isaac-world/sendify/issues/107), [#108](https://github.com/isaac-world/sendify/issues/108)

## Context

v1 is the web app in `src/sendify-web`. [ADR 0004](adr-0004-web-then-bot-then-native.md) places a Telegram client after that web MVP and before the native Android and iOS apps. Phase 4 now covers two Telegram surfaces: a Mini App that opens the same web screens inside Telegram, and a bot in `src/Sendify.Bot` for chat flows.

The bot is not built yet. `src/Sendify.Bot` is a Worker that stays running and has no Telegram behaviour. The Mini App shell in `src/sendify-web` detects Telegram, syncs the Parcel Pine theme, applies safe-area insets, and wires `BackButton`. `POST /api/v1/auth/telegram` verifies Mini App `initData` and issues a Sendify session when that Telegram user is already linked.

Contact after a match stays off-platform. [ADR 0007](adr-0007-off-platform-contact.md) already opens `wa.me` and `t.me` deeplinks and logs a `ContactEvent`.

## Decision

Phase 4 ships a Telegram Mini App and a Telegram bot. Both call `Sendify.Api` under `/api/v1/`. Neither talks to PostgreSQL.

### Telegram Mini App

The Mini App wraps `src/sendify-web`. It does not copy the screens into a second UI.

- A typed adapter reads `window.Telegram?.WebApp`. Inside Telegram the app calls `ready()` and `expand()` on boot. A standalone browser keeps the current shell.
- When the stored theme is `system` ([ADR 0014](adr-0014-theme.md)), the Mini App follows Telegram `colorScheme` (`light` or `dark`) and keeps the Parcel Pine tokens ([ADR 0012](adr-0012-tailwind-design-tokens.md)). Layout respects Telegram safe-area and viewport insets so the header and bottom sheets stay visible. Telegram `BackButton` drives React Router while the Mini App is open.
- The client sends Telegram `initData` to the API. The API checks the HMAC-SHA256 signature with the bot token and rejects a missing, tampered, or stale payload, including an `auth_date` outside the freshness window. The API never trusts a Telegram user id supplied by the client.
- A verified Telegram user who is already linked receives a standard Sendify session: access JWT in the response body, and the `sendify_refresh_token` httpOnly cookie ([ADR 0005](adr-0005-phone-otp-jwt.md)). A first-time Telegram user still completes phone OTP so the account is a Sendify phone account.

### Telegram bot

`src/Sendify.Bot` is the chat client. Registration, posting a trip, posting a send request, viewing matches, changing status, and logging contact all go through `/api/v1/` over HTTP, including `POST /api/v1/auth/otp/send` and `POST /api/v1/auth/otp/verify`. The bot stores session tokens per Telegram chat and does not log them.

Development uses long polling. Production uses webhooks and accepts a request only when `X-Telegram-Bot-Api-Secret-Token` matches the configured secret.

### Contact channels

WhatsApp Flows and Meta Messenger are permanently out of scope. After a match, Sendify still opens the traveler's existing apps. WhatsApp stays `https://wa.me/{digits}` and Telegram stays `https://t.me/+{digits}`. Each successful hand-off still logs a `ContactEvent`.

```mermaid
sequenceDiagram
    actor Person
    participant MiniApp as Mini App (sendify-web)
    participant Bot as Sendify.Bot
    participant Api as Sendify.Api

    Person->>MiniApp: Open Sendify in Telegram
    MiniApp->>Api: POST initData
    Api->>Api: HMAC-SHA256 and auth_date check
    Api-->>MiniApp: JWT and sendify_refresh_token cookie
    MiniApp->>Api: /api/v1/ with the JWT

    Person->>Bot: Chat command
    Bot->>Api: /api/v1/ over HTTP
    Api-->>Bot: JSON
    Bot-->>Person: Reply in Telegram
```

## Alternatives considered

- A second Telegram UI with its own screens. Not the plan. The Mini App reuses `src/sendify-web`.
- Letting the bot read PostgreSQL or call Application handlers in-process. Not the plan. The bot is an HTTP client of `/api/v1/`, the same boundary as the web app.
- Trusting `initData` in the browser, or accepting a client-supplied Telegram user id. Not allowed. Only the API verifies the signature and `auth_date`.
- WhatsApp Flows or Meta Messenger as first-party clients. Permanently skipped. Contact stays a deeplink plus a `ContactEvent`.
- Long polling in Production. Not the plan. Production uses a secret-token webhook. Development keeps long polling.

## Consequences

- Mini App, bot, API, security, and setup docs are updated when those surfaces land. The Mini App shell is in `src/sendify-web`. `POST /api/v1/auth/telegram` verifies `initData` and issues a session for a linked user. The bot routes and the BotFather steps are still to be built.
- Linking a Telegram user id needs a stored association on the Sendify user. `users.telegram_user_id` is that association. It is optional and unique when present.
- [ADR 0004](adr-0004-web-then-bot-then-native.md) still orders the web app, then Telegram, then the native apps. Phase 4 is the Mini App and the bot together.
