# Documentation standards

This page holds the documentation standards from `AGENTS.md` (§8), including the rule that a pull request which changes a decision, a setup step, or the data model updates the matching ADR or guide. The same rule is in [`AGENTS.md`](../../AGENTS.md). The index is [docs/architecture/README.md](../architecture/README.md).

## 8. Documentation Standards

- Docs live in `/docs/` as Markdown (`.md`).
- [docs/architecture/README.md](../architecture/README.md) is the index. It lists every doc in the repository, each with a one-line description. A pull request that adds, removes, or renames a doc updates that index in the same pull request.
- Every real decision is an ADR: `docs/architecture/adr-NNNN-title.md`. The number is four digits. The title is kebab-case. Each ADR has these sections: Status, Date, Context, Decision, Alternatives considered, Consequences.
- A pull request that changes a decision, a setup step, or the data model adds or updates the matching ADR or guide in the same pull request, and keeps the index current. A setup change updates the guide under `docs/guides/`. A data-model change updates the ERD and the ADR that owns that model.
- Diagrams use **Mermaid** inside Markdown. No image files for diagrams.
- How-to docs live in `docs/guides/`: local development, onboarding, and deployment.

### Required diagrams (create before coding begins)

1. **System Context** (C4 Level 1) — `docs/architecture/c4-context.md`
2. **Container Diagram** (C4 Level 2) — `docs/architecture/c4-containers.md`
3. **Entity-Relationship Diagram** — `docs/architecture/erd.md`
4. **Matching Algorithm Flowchart** — `docs/architecture/matching-flow.md`
5. **User Journey — Sender contacts Traveler** — `docs/architecture/user-journey-contact.md`
6. **CI/CD Pipeline Diagram** — `docs/architecture/cicd-pipeline.md`

### Mermaid example (ERD starter)

```mermaid
erDiagram
    USER {
        uuid id PK
        string phoneNumber
        string displayName
        datetime createdAt
    }
    TRIP {
        uuid id PK
        uuid travelerId FK
        string fromCity
        string toCity
        date travelDate
        decimal maxWeightKg
        decimal price
        string currency
        string status
    }
    SEND_REQUEST {
        uuid id PK
        uuid senderId FK
        string fromCity
        string toCity
        date deadline
        string parcelType
        decimal weightKg
        string status
    }
    CONTACT_EVENT {
        uuid id PK
        uuid senderId FK
        uuid travelerId FK
        uuid tripId FK
        uuid sendRequestId FK
        string channel
        datetime occurredAt
    }
    USER ||--o{ TRIP : "posts as traveler"
    USER ||--o{ SEND_REQUEST : "posts as sender"
    USER ||--o{ CONTACT_EVENT : "initiates"
```

`USER.phoneNumber` in this starter diagram is the encrypted E.164 value (see §13 and §14.5).

§13 is the [security baseline](security.md). §14.5 is [phone numbers](localisation.md).

---
