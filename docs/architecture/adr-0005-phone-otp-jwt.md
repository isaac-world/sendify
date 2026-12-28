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

The API still returns the refresh token in JSON so a native client, or any caller that is not a browser, can keep sending `{ "refreshToken" }` to `POST /api/v1/auth/refresh`. Verify and refresh also set the refresh token in the `sendify_refresh_token` cookie: `HttpOnly`, `SameSite=Lax`, `Path=/api/v1/auth`, and `Expires` equal to the refresh-token lifetime. `Secure` is set outside Development, and on HTTPS in Development. Logout clears that cookie and still revokes the user's refresh tokens.

The web app keeps the access token in memory (Zustand). It does not put the refresh token in Zustand, `localStorage`, or `sessionStorage`. Verify, refresh, and logout send `credentials: 'include'`. Refresh from the web app posts an empty JSON object and relies on the cookie. On load, the app calls refresh before it treats the person as signed out. CORS allows credentials for the configured origins only. A wildcard origin is rejected.

## Alternatives considered

- A separate login route for people who already have an account. Not added. Send and verify serve both cases, and the send response looks the same.
- A password. Not part of the product. `AGENTS.md` leaves social login for later. It is not built.
- ASP.NET Core Identity. Not used. See [ADR 0003](adr-0003-dotnet-clean-architecture.md).
- Keep the refresh token in `sessionStorage` for the browser tab. That survived a reload, and script on the page could read it. The httpOnly cookie keeps the token off JavaScript.
- Return the refresh token only in the cookie and drop it from JSON. Native clients in a later phase still need the JSON field, and existing API callers already send it in the body.

## Consequences

- Clients sign in with the same two calls after sign-out. An example on the English screen is Poland, national number `512 345 678`, sent as `+48512345678`.
- Stolen refresh tokens are limited by rotation and by the 30-day lifetime. A second sign-in on another device keeps the first session until that refresh token expires or is logged out.
- The SMS provider is still open. Local Development prints the code in the API log.
