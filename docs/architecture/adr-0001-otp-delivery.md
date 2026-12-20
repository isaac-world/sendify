# ADR 0001: OTP delivery stays behind a port

- Status: Accepted
- Date: 2026-11-12
- Pull request: [#87](https://github.com/isaac-world/sendify/pull/87)

## Context

Sign-in and registration share one OTP send to an E.164 phone number. The product is free at launch, and no SMS provider is chosen. A paid provider SDK would pick a vendor and add cost before that decision.

OTP codes and full phone numbers must not appear in production logs. The stored phone is the encrypted E.164 value. API responses show the last 4 digits.

## Decision

`IOtpSender` in the Application layer is the only delivery port. The API registers one implementation:

- `DevelopmentOtpSender` when `ASPNETCORE_ENVIRONMENT` is `Development`. It logs `Development OTP for phone ending {Last4} is {Code}` and nothing else. If that process is not Development, it throws `OtpDeliveryUnavailableException`.
- `UnconfiguredOtpSender` in every other environment. It throws the same exception and does not log the code or the phone number.

The exception message is the error code `otp.delivery_unavailable`. The API maps that to HTTP 503. The response body does not contain the code or the phone number.

## Alternatives considered

- Choosing Twilio, AWS SNS, or Telegram OTP now. Left open. This is Open Question #2 in [roadmap](../guides/roadmap.md).
- Logging the full phone number or the code outside Development. Rejected. Production logs must not contain either value.

## Consequences

A real provider can be added later without changing the send and verify routes:

1. Implement `IOtpSender.SendAsync`.
2. Register that implementation instead of `UnconfiguredOtpSender` in `SendifyApiBuilder`.
3. Read provider credentials from configuration. Do not log the code or the full phone number.
4. Keep `DevelopmentOtpSender` for local runs so developers do not need a provider account.

No provider package is referenced until Open Question #2 is decided. Local sign-in copies the code from the Development log. See the [API note](../api/README.md).
