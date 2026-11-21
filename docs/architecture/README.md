# Architecture

The diagrams below are the source for the Sendify shape. The domain model, the initial schema, and the `/api/v1` routes are in the code. Native apps and the Telegram bot come later.

| Document | What it shows |
| --- | --- |
| [C4 context](c4-context.md) | Senders, travelers, Sendify, the OTP SMS provider, and contact apps |
| [C4 containers](c4-containers.md) | Web app, API, Telegram bot, PostgreSQL, and the two native apps |
| [ERD](erd.md) | User, Trip, SendRequest, ContactEvent, and CityAlias |
| [Matching flow](matching-flow.md) | The seven conditions that make a match |
| [Contact journey](user-journey-contact.md) | A sender contacting a traveler |
| [CI/CD pipeline](cicd-pipeline.md) | Pull request, main, staging, and production |
| [OTP delivery](adr-0001-otp-delivery.md) | Why OTP SMS stays behind `IOtpSender` |
| [Design tokens](../design/tokens.md) | Colors, type, spacing, radius, and touch size for web, and later for Compose and SwiftUI |
