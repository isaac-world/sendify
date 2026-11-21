# ADR 0015: OTP resend waits 30 seconds on screen, and the server allows 3 codes per hour

- Status: Accepted
- Date: 2026-11-21
- Pull requests: [#85](https://github.com/isaac-world/sendify/pull/85), [#93](https://github.com/isaac-world/sendify/pull/93)

## Context

A person who does not see the SMS will tap resend. Two limits apply. The server must cap how many codes one phone can receive. The verification screen must also avoid a second tap while the person is still waiting.

The hourly cap has been in `OtpPolicy` since the domain model. The 30-second wait on the screen arrived with the sign-in UI in pull request #93.

## Decision

- The verification screen disables **Resend** for 30 seconds (`resendCooldownSeconds` in `src/sendify-web/src/auth/resendCooldown.ts`). The button label counts down with `otp.resendIn`. A successful resend starts the 30 seconds again.
- The server allows 3 sends per phone per hour (`OtpPolicy.MaxSendsPerWindow` and `OtpPolicy.SendWindow`). The fourth send in that hour returns 429 `otp.rate_limited`.
- The screen also stops offering resend once it has counted 3 sends for this attempt (`otpMaxSendsPerHour`).
- The code itself is 6 digits, lives 5 minutes, and locks after 3 wrong tries. Those rules are in [ADR 0005](adr-0005-phone-otp-jwt.md).

The 30-second wait is enforced in the browser. The API does not read that timer.

## Alternatives considered

- Enforcing the 30-second wait on the server. Not done. A client that calls send again during those 30 seconds is still accepted until the hourly cap.
- A longer client wait that replaces the hourly cap. Not done. Both limits stay. The hourly cap is the one the API enforces.

## Consequences

- Copy for the English screen should keep the two limits separate: a short wait on this page, and 3 codes per hour from the server.
- A change to either number updates this ADR. The server number lives in `OtpPolicy`. The screen number lives in `resendCooldown.ts`.
