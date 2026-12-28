# API

The HTTP API is versioned under `/api/v1/`. JSON property names are camelCase. Errors use `application/problem+json`:

```json
{
  "type": "otp.incorrect",
  "title": "The code is incorrect.",
  "status": 401,
  "errors": [{ "code": "otp.incorrect", "message": "The code is incorrect." }]
}
```

Generated OpenAPI is `GET /openapi/v1.json`. Swagger UI is `GET /swagger`. Both are anonymous. In Development the API applies EF Core migrations on startup. Other environments do not. Apply the schema with `dotnet ef database update` before starting a non-Development host.

The host returns 503 `api.not_configured` for `/api` when the connection string or any of `SENDIFY_PHONE_ENCRYPTION_KEY`, `SENDIFY_PHONE_LOOKUP_KEY`, and `SENDIFY_JWT_SIGNING_KEY` is missing. `/` stays 404. CORS allows the origins in `Cors:Origins` (`http://localhost:5173` and `http://localhost:4173` by default) and allows credentials for those origins. A wildcard origin is rejected.

Every route except the auth routes and the two public reads requires a bearer access token. The access token lasts 15 minutes (`iss` `sendify`, `aud` `sendify-web`, `sub` is the user id, `phone_last4` is the last 4 digits). The refresh token lasts 30 days. Only its SHA-256 hash is stored.

Phone numbers in responses are the last 4 digits. The contact deeplink is the exception: WhatsApp, Telegram, SMS, and Call links contain the traveler's E.164 number, and an email link contains the traveler's email. That is what the native app needs to open. Trip and send-request JSON never include the full number or the email.

`POST /api/v1/auth/otp/send` and `POST /api/v1/auth/otp/verify` are the sign-in flow for a new phone and for an existing phone. There is no separate login route. Send returns the same `200` body for both. It does not say whether the number is already registered. Verify creates the user when the number is new, and signs in the existing user otherwise. Both receive a new access token and refresh token. The verify body does not add a field for that distinction. Verify accepts optional `initData`. When that field is present the API re-verifies the Telegram Mini App payload and links the verified Telegram user id to the signed-in account. Verify and refresh also set the `sendify_refresh_token` httpOnly cookie (`SameSite=Lax`, `Path=/api/v1/auth`). `POST /api/v1/auth/telegram` accepts Mini App `initData`, checks the HMAC-SHA256 signature and `auth_date`, and never trusts a client-supplied Telegram user id. A linked Telegram user receives the same token response as OTP verify, plus the refresh cookie. An unlinked verified user receives `200` `{ "linked": false }` and no tokens. `POST /api/v1/auth/refresh` continues a session. It reads `refreshToken` from the JSON body when that field is present, and otherwise from the cookie. An empty body with the cookie is valid. Missing both is 400 `refresh_token.required`. Reusing a refresh token that was already rotated revokes the remaining tokens in that family. A new sign-in does not revoke refresh tokens that are still active. Logout clears the cookie.

Status changes are last-write-wins. Two overlapping updates do not use a row version.

## Development OTP

`ASPNETCORE_ENVIRONMENT=Development` registers `DevelopmentOtpSender`. The API log line is:

```text
Development OTP for phone ending 5678 is 123456
```

The HTTP response never includes the code. Outside Development the sender is `UnconfiguredOtpSender`, which returns 503 `otp.delivery_unavailable` and does not log the code or the phone number. A real SMS provider plugs in through `IOtpSender`. See [ADR 0001](../architecture/adr-0001-otp-delivery.md). Open Question #2 stays open.

## Auth

| Method | Path | Auth | Success |
| --- | --- | --- | --- |
| POST | `/api/v1/auth/otp/send` | anonymous | 200 `{ "expiresAt": "..." }` |
| POST | `/api/v1/auth/otp/verify` | anonymous | 200 token response |
| POST | `/api/v1/auth/telegram` | anonymous | 200 linked session or `{ "linked": false }` |
| POST | `/api/v1/auth/refresh` | anonymous | 200 token response |
| POST | `/api/v1/auth/logout` | bearer | 204 |

```bash
curl -s -X POST http://localhost:5048/api/v1/auth/otp/send \
  -H 'Content-Type: application/json' \
  -d '{"phoneNumber":"+48512345678"}'

curl -s -X POST http://localhost:5048/api/v1/auth/otp/verify \
  -H 'Content-Type: application/json' \
  -d '{"phoneNumber":"+48512345678","code":"123456"}'
```

The verify body is `accessToken`, `refreshToken`, `expiresAt`, `refreshTokenExpiresAt`, `userId`, and `phoneLast4`. For an existing phone, `userId` is that account. The paths stay `/api/v1/auth/otp/send` and `/api/v1/auth/otp/verify`. Optional verify field `initData` is the raw Telegram Mini App query string.

```bash
curl -s -X POST http://localhost:5048/api/v1/auth/telegram \
  -H 'Content-Type: application/json' \
  -d '{"initData":"query_id=...&user=...&auth_date=...&hash=..."}'
```

Telegram `initData` is checked with `secret_key = HMAC-SHA256("WebAppData", bot_token)` and a constant-time hash comparison. The bot token is `SENDIFY_TELEGRAM_BOT_TOKEN`. The freshness window is `SENDIFY_TELEGRAM_INITDATA_MAX_AGE_SECONDS` (default 86400). Missing `initData` is 400 `telegram.init_data_required`. A payload that cannot be parsed is 400 `telegram.init_data_malformed`. A bad signature is 401 `telegram.init_data_invalid`. An `auth_date` older than the freshness window is 401 `telegram.init_data_expired`. A missing bot token is 503 `telegram.not_configured`. Linking a Telegram user id that already belongs to another account is 409 `telegram.already_linked`. Linking a second Telegram id onto an account that already has one is 409 `telegram.user_already_linked`.

Wrong, expired, reused, or unknown codes and refresh tokens are 401. A verify call with no code on file is 401 `otp.not_found` whether or not the phone has an account. The third wrong attempt, and a fourth send inside an hour, are 429. Those limits apply to a new phone and to an existing phone. Logout of an already-revoked refresh token is 401 `refresh_token.invalid`. Presenting a rotated refresh token again is 401 `refresh_token.reused` and revokes the family.

## Trips

| Method | Path | Auth | Success |
| --- | --- | --- | --- |
| POST | `/api/v1/trips` | bearer | 201 and `Location` |
| GET | `/api/v1/trips` | bearer | 200 array |
| GET | `/api/v1/trips/{id}` | anonymous | 200 |
| PUT | `/api/v1/trips/{id}/status` | bearer, owner | 200 |
| GET | `/api/v1/trips/{id}/matches` | bearer, owner | 200 array |

`GET /api/v1/trips` returns the signed-in traveler's own trips in every status (`Active`, `Occupied`, and `Cancelled`), including trips past `expires_at`. `expiresAt` is unchanged so the dashboard can label an expired trip. Results are ordered by `travelDate` descending, then `id` ascending. The list is empty when the traveler has posted none.

```bash
curl -s -X POST http://localhost:5048/api/v1/trips \
  -H "Authorization: Bearer $ACCESS_TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{
    "fromCity":"Bakı",
    "fromCountry":"AZ",
    "toCity":"Gəncə",
    "toCountry":"AZ",
    "travelDate":"2026-12-15",
    "acceptedParcelTypes":["Documents"],
    "maxWeightKg":5,
    "priceAmount":20,
    "priceCurrency":"AZN",
    "priceNegotiable":false,
    "contactChannels":["WhatsApp"],
    "notes":null,
    "email":null
  }'
```

City names are stored trimmed, collapsed, and title-cased with `az-AZ`. Aliases such as Baku and Bakı are resolved when matching. They are not rewritten on write. `priceNegotiable: true` omits the amount and currency. An Email channel requires `email`.

`PUT` body is `{ "status": "Active" }`, `"Occupied"`, or `"Cancelled"`. Those map to reactivate, deactivate, and cancel. An unknown status is 400. An illegal transition is 422. Another user's trip is 403. A cancelled trip is 404 on GET. An occupied trip remains readable and is excluded from match lists.

## Send requests

| Method | Path | Auth | Success |
| --- | --- | --- | --- |
| POST | `/api/v1/send-requests` | bearer | 201 and `Location` |
| GET | `/api/v1/send-requests` | bearer | 200 array |
| GET | `/api/v1/send-requests/{id}` | anonymous | 200 |
| PUT | `/api/v1/send-requests/{id}/status` | bearer, owner | 200 |
| GET | `/api/v1/send-requests/{id}/matches` | bearer, owner | 200 array |

`GET /api/v1/send-requests` returns the signed-in sender's own requests in every status (`Open`, `Matched`, and `Closed`). Results are ordered by `deadline` descending, then `id` ascending. The list is empty when the sender has posted none.

The status body must be `{ "status": "Closed" }`. Any other value is 422. Closing twice is 422. Another user's request is 403. A closed request is 404 on GET. A matched request stays readable.

## Matches

Both match routes use the seven conditions in [product rules](../guides/product.md) (§4.4) and skip trips whose `expires_at` is in the past. Send-request matches are ordered by travel date, then id. Trip matches are ordered by deadline, then id. A route, date, type, or weight mismatch returns an empty array. A missing resource is 404. A caller who does not own the resource is 403.

## Contact

`POST /api/v1/contact-events` requires the bearer token of the sender who owns the send request. The body is `{ "tripId", "sendRequestId", "channel" }`. Success is 201:

```json
{ "id": "...", "channel": "WhatsApp", "deeplink": "https://wa.me/48512345678" }
```

| Channel | Deeplink |
| --- | --- |
| WhatsApp | `https://wa.me/{digits}` |
| Telegram | `https://t.me/+{digits}` |
| Sms | `sms:+E164` |
| Call | `tel:+E164` |
| Email | `mailto:{address}` |

`{digits}` is the E.164 value without the leading `+`. Telegram uses that phone link. The traveler profile has no username. A pair that does not match is 403. An occupied, cancelled, or expired trip is 422. An unknown channel is 400.
