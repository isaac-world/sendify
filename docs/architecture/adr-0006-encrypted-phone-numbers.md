# ADR 0006: Phone numbers are encrypted, and the UI shows the last 4 digits

- Status: Accepted
- Date: 2026-11-10
- Pull requests: [#82](https://github.com/isaac-world/sendify/pull/82), [#85](https://github.com/isaac-world/sendify/pull/85)

## Context

OTP delivery and contact deeplinks need the real phone number. A one-way hash cannot be turned back into that number, so it cannot feed those flows. The screen should still avoid showing the whole number.

Pull request #82 recorded encryption in `AGENTS.md`. The Phase 1 schema stores it.

## Decision

The normalised E.164 value is encrypted at rest with AES-GCM (`AesGcmSecretProtector`).

- `SENDIFY_PHONE_ENCRYPTION_KEY` encrypts the number (`SecretPurpose` `sendify.phone`). The key is 32 bytes, base64.
- `SENDIFY_PHONE_LOOKUP_KEY` is a separate HMAC key (`sendify.phone.lookup`) so a lookup does not use the encryption key as a hash.
- The last 4 digits are stored beside the ciphertext for display (`StoredPhoneLast4`).
- OTP codes use the same protector (`sendify.otp.code`).
- API responses and the web UI show those 4 digits. The contact deeplink is the exception: WhatsApp, Telegram, SMS, and Call links contain the traveler's E.164 number, and an email link contains the traveler's email. Trip and send-request JSON do not include the full number or the email.
- The API accepts any valid libphonenumber value. The web picker offers the countries in [ADR 0016](adr-0016-locales-and-phone-countries.md).

The host returns 503 `api.not_configured` for `/api` when the connection string or any of the three `SENDIFY_*` keys is missing. The third key is `SENDIFY_JWT_SIGNING_KEY`.

## Alternatives considered

- A one-way hash of the phone number. Rejected in pull request #82. OTP SMS and contact links need the reversible number.
- Showing the full number on trip cards and in the header. Rejected. The UI shows the last 4 digits. The deeplink is the place the full number is returned.

## Consequences

- Losing the encryption key makes stored numbers unreadable. The keys are generated locally and are not committed. `.env.example` lists the names with empty values.
- Logs in Development may include the last 4 digits and, for the Development OTP sender only, the code. They must not include the full number.
- A contact deeplink is visible to the signed-in sender who owns the send request. That is the hand-off described in [ADR 0007](adr-0007-off-platform-contact.md).
