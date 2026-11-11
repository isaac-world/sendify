# Architecture

Phase 0 records the target shape of Sendify. The diagrams below are the source for later implementation. This phase does not add the domain schema, API routes, or matching code.

| Document | What it shows |
| --- | --- |
| [C4 context](c4-context.md) | Senders, travelers, Sendify, the OTP SMS provider, and contact apps |
| [C4 containers](c4-containers.md) | Web app, API, Telegram bot, PostgreSQL, and the two native apps |
| [ERD](erd.md) | User, Trip, SendRequest, ContactEvent, and CityAlias |
| [Matching flow](matching-flow.md) | The seven conditions that make a match |
| [Contact journey](user-journey-contact.md) | A sender contacting a traveler |
| [CI/CD pipeline](cicd-pipeline.md) | Pull request, main, staging, and production |
