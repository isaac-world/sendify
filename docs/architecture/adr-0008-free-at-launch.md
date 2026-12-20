# ADR 0008: Free at launch, with no payments and no logistics in the product

- Status: Accepted
- Date: 2026-11-10
- Pull request: [#82](https://github.com/isaac-world/sendify/pull/82)

## Context

Sendify introduces a sender to a traveler who is already making the trip. The traveler and the sender agree the carrying price themselves. The company has not chosen how, or whether, the product will earn money later.

## Decision

The app is free for people at launch.

- The product does not take a payment.
- The product does not book transport, insure a parcel, or move the parcel.
- A trip can record the traveler's asking price (an amount and an ISO 4217 code, or negotiable). Sendify stores that statement and does not collect it.
- There is no checkout, wallet, or payout route.

A later model (ads, a premium feature, a transaction fee, or another option) is Open Question #4. It stays open.

## Alternatives considered

- Charging a transaction fee, selling ads, or adding a paid tier at launch. Not chosen. Open Question #4 lists those ideas and leaves them undecided.
- Handling payment or delivery inside the product. Not part of the product. Contact stays on the deeplinks in [ADR 0007](adr-0007-off-platform-contact.md).

## Consequences

- Price fields on a trip are information for the other person. They are not a charge.
- Legal terms for what a traveler carries, including Food, are pre-launch work in Phase 6 of [roadmap](../guides/roadmap.md). They are not written in this repository.
- Hosting should stay on a free tier until usage or a limit requires a paid plan. Which host is still open. See the [deployment guide](../guides/deployment.md).
