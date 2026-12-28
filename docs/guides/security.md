# Security baseline

This page holds the security baseline from `AGENTS.md` (§13). Phone storage is also [ADR 0006](../architecture/adr-0006-encrypted-phone-numbers.md). OTP sign-in is [ADR 0005](../architecture/adr-0005-phone-otp-jwt.md). Resend limits are [ADR 0015](../architecture/adr-0015-otp-resend-limits.md).

## 13. Security Baseline

- OTP codes expire in 5 minutes; max 3 attempts per session
- JWT access tokens expire in 15 minutes; refresh tokens in 30 days
- All endpoints except `/auth/*` require a valid JWT
- Phone numbers are stored encrypted at rest (the normalised E.164 value) so the real number can be used for OTP and contact deeplinks. A one-way hash is not sufficient for those flows. The UI shows only the last 4 digits.
- OTP send returns the same response for a new number and an existing number. It does not reveal whether the phone is registered
- Rate limiting on OTP send: max 3 requests per phone per hour
- HTTPS enforced in all environments except `localhost`
- Input validation via FluentValidation on all API request DTOs
- CORS restricted to known frontend origins, with credentials allowed for those origins only. A wildcard origin is not used.
- The web refresh token is stored in the `sendify_refresh_token` httpOnly cookie (`SameSite=Lax`, `Path=/api/v1/auth`). The access token stays in memory.
- Telegram Mini App `initData` is verified only on the API. The secret key is `HMAC-SHA256("WebAppData", bot_token)`. The hash comparison is constant-time. `auth_date` must fall inside `SENDIFY_TELEGRAM_INITDATA_MAX_AGE_SECONDS` (default 86400). The API never trusts a Telegram user id supplied by the client. The bot token stays in `SENDIFY_TELEGRAM_BOT_TOKEN` and is not stored in source.
- A verified Telegram user who is already linked receives the standard access JWT and `sendify_refresh_token` cookie. An unlinked user completes phone OTP. Verify re-checks `initData` before it stores `users.telegram_user_id`.

---
