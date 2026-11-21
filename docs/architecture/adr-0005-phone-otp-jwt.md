# ADR 0005: Phone OTP and JWT, including an existing user

- Status: Accepted
- Date: 2026-11-19
- Pull requests: [#87](https://github.com/isaac-world/sendify/pull/87), [#92](https://github.com/isaac-world/sendify/pull/92)

## Context

A phone number is the account. The product has no password. The same person may be new or may already have an account. The send call must not reveal which one it is.

Pull request #87 added the OTP and token routes. Pull request #92 made verify sign in an existing user through those same routes.

## Decision

`POST /api/v1/auth/otp/send` and `POST /api/v1/auth/otp/verify` are the only sign-in flow. There is no separate login route.

- Send returns `200` with `{ "expiresAt" }` for a new number and for an existing number.
- Verify creates the user when the number is new, and signs in the existing user otherwise. Both receive a new access token and a new refresh token. The body does not say which of the two happened.
- The access token lasts 15 minutes. Claims include `iss` `sendify`, `aud` `sendify-web`, `sub` (the user id), and `phone_last4`.
- The refresh token lasts 30 days. Only its SHA-256 hash is stored. `POST /api/v1/auth/refresh` rotates it. Presenting a token that was already rotated revokes the remaining tokens in that family.
- A new sign-in does not revoke refresh tokens that are still active.
- `POST /api/v1/auth/logout` revokes the presented refresh token.
- The code is 6 digits, lives 5 minutes, and locks after 3 wrong tries. A phone can be sent at most 3 codes per hour. The on-screen resend wait is [ADR 0015](adr-0015-otp-resend-limits.md).
- Delivery of the SMS is [ADR 0001](adr-0001-otp-delivery.md). Outside Development, send returns 503 until a provider is registered.

The web app keeps the access token in memory. The refresh token is kept for the browser tab and sent to the refresh route. The API returns that token in JSON. It does not set an httpOnly cookie.

## Alternatives considered

- A separate login route for people who already have an account. Not added. Send and verify serve both cases, and the send response looks the same.
- A password. Not part of the product. `AGENTS.md` leaves social login for later. It is not built.
- ASP.NET Core Identity. Not used. See [ADR 0003](adr-0003-dotnet-clean-architecture.md).

## Consequences

- Clients sign in with the same two calls after sign-out. An example on the English screen is Poland, national number `512 345 678`, sent as `+48512345678`.
- Stolen refresh tokens are limited by rotation and by the 30-day lifetime. A second sign-in on another device keeps the first session until that refresh token expires or is logged out.
- The SMS provider is still open. Local Development prints the code in the API log.
