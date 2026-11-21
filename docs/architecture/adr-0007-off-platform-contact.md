# ADR 0007: Contact happens outside Sendify

- Status: Accepted
- Date: 2026-11-10
- Pull requests: [#81](https://github.com/isaac-world/sendify/pull/81), [#87](https://github.com/isaac-world/sendify/pull/87)

## Context

Sendify matches a sender with a traveler. It does not carry the parcel and it does not take payment. After a match, the two people need a way to talk. The product uses apps they already have.

## Decision

The sender contacts the traveler outside Sendify.

1. The sender chooses **Contact** on a matching trip.
2. The system shows the traveler's `ContactChannel` list: SMS, Call, WhatsApp, Telegram, Email.
3. `POST /api/v1/contact-events` checks that the caller owns the send request and that the pair still matches. Success stores a `ContactEvent` and returns a deeplink.
4. The event stores the sender id, the traveler id, the trip id, the send-request id, the channel, and the time. It does not add personal data beyond those records.
5. The response includes the deeplink. The sender opens it in the matching app. The conversation continues there. The web screen that starts this is still a placeholder. The API route exists.

| Channel | Deeplink |
| --- | --- |
| SMS | `sms:+E164` |
| Call | `tel:+E164` |
| WhatsApp | `https://wa.me/{digits}` |
| Telegram | `https://t.me/+{digits}` |
| Email | `mailto:{address}` |

`{digits}` is the E.164 value without the leading `+`. Telegram uses the phone link. The profile has no Telegram username.

There is no message table and no chat route. An occupied, cancelled, or expired trip is rejected. The [contact journey](user-journey-contact.md) is the picture of this flow.

## Alternatives considered

- An in-app chat. Not in the domain model, the schema, or the API.
- Sending the message through Sendify as a proxy. Not the design. Sendify builds the link and records that a contact happened.

## Consequences

- The traveler must have chosen at least one channel on the trip. An Email channel requires an email address on that trip.
- The deeplink contains the phone number or the email. Clients should treat that response as the hand-off, not as a field to show in a list. See [ADR 0006](adr-0006-encrypted-phone-numbers.md).
- Match cards and the contact button are still placeholders in the web app. The API route exists.
