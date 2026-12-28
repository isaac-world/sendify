# Conventions

This page holds the domain language, the testing standards, the git rules, the code-generation rules, and the definition of done from `AGENTS.md` (§§3, 7, 10, 12, and 16). The short form of pull requests and how to build is in [`AGENTS.md`](../../AGENTS.md).

## 3. Domain Language (Ubiquitous Language)

Always use these exact terms in code, tests, docs, and conversations:

|Term|Meaning|
|---|---|
|`Trip`|A traveler's posted journey|
|`SendRequest`|A sender's posted parcel need|
|`Match`|A pairing of a Trip and a SendRequest that satisfies routing/date/weight constraints|
|`Contact`|The act of a sender initiating communication with a traveler|
|`ContactChannel`|One of: SMS, Call, WhatsApp, Telegram, Email|
|`Traveler`|User acting in traveler mode|
|`Sender`|User acting in sender mode|
|`ParcelType`|Category of item (e.g. Documents, Electronics, Clothing, Food, Fragile)|
|`TripStatus`|`Active`, `Occupied`, or `Cancelled`|
|`SendRequestStatus`|`Open`, `Matched`, or `Closed`|

---

## 7. BDD & Testing Standards

### 7.1 BDD Approach

- Use **Reqnroll** (C#) for business and domain behaviour specs. Reqnroll is the current Cucumber-style BDD framework for .NET. It runs on xUnit, which this project already uses.
- Reqnroll and Playwright are different layers. Reqnroll covers business and domain behaviour with Gherkin `.feature` files written before implementation. Playwright + TypeScript covers web end-to-end tests (§7.4). Keep both. Do not replace either tool with the other.
- Feature files live in `tests/Sendify.Application.Tests/Features/`
- Every use case must have at least one `.feature` file before implementation begins
- Follow the **Given / When / Then** format strictly; no "And" chains longer than 3 steps

Example feature file skeleton:

```gherkin
Feature: Matching trips to send requests

  Scenario: Traveler trip matches sender request on same route and date
    Given a traveler has posted a trip from "Tbilisi" to "Istanbul" on "2025-06-15"
    And the trip accepts "Documents" up to 5 kg at 20 GEL
    And a sender has posted a request from "Tbilisi" to "Istanbul" by "2025-06-20"
    And the request is for "Documents" weighing 2 kg
    When the matching engine runs
    Then the trip appears in the sender's dashboard
    And the send request appears in the traveler's dashboard
```

### 7.2 Unit Tests

- **Framework:** xUnit
- **Mocking:** NSubstitute
- **Assertion:** FluentAssertions
- Target: Domain layer 100% coverage; Application layer ≥ 90%

### 7.3 Integration Tests

- Use `WebApplicationFactory<Program>` with a real PostgreSQL test container (`Testcontainers.PostgreSQL`)
- Every API endpoint must have at least one happy-path and one error-path integration test

### 7.4 E2E Tests

- Web: Playwright + TypeScript. This is the web end-to-end layer only. It does not replace Reqnroll domain specs, and Reqnroll does not replace Playwright. Tests live in `src/sendify-web/e2e/`. Run them with `npm run test:e2e`.
- Mobile: Compose UI Test / Espresso (Android) and XCUITest (iOS), or Appium (decided per platform capacity)
- Pull requests to `main` run the Chromium Playwright job in `.github/workflows/pr.yml`. The default target is the local CI stack. `E2E_BASE_URL` can point the same suite at staging once that environment exists.

### 7.5 Test Naming Convention

```
MethodName_StateUnderTest_ExpectedBehavior
// e.g.
Match_WhenTripWeightLessThanParcel_ReturnsNoMatch
```

---

## 10. Git & Branching Strategy

### Branch model: **GitHub Flow** (simple, suits small team)

```
main          ← always deployable
feature/xxx   ← one branch per feature/fix, short-lived
```

### Commit message format (Conventional Commits)

```
<type>(<scope>): <short description>

Types: feat | fix | docs | test | refactor | chore | ci
Scope: domain | api | web | mobile | bot | infra | matching

Examples:
feat(matching): implement route-based trip matching algorithm
test(api): add integration tests for POST /trips
docs(arch): add C4 container diagram
```

### PR Rules

- PRs must reference an issue (`Closes #N`)
- All CI checks must be green before merge
- Request review when a reviewer is available. Review is encouraged.
- A second human approval is not a hard blocker. The repo owner may merge without a second reviewer when no reviewer is available.
- Squash merge to keep `main` history clean

---

## 12. Code Generation Rules

When generating any code for this project:

1. **Always follow Clean Architecture layer boundaries.** Domain never references Infrastructure. Application never references API.
2. **Domain entities are pure C# — no EF Core attributes on domain models.** Use EF configuration classes in Infrastructure.
3. **Use records for value objects**, classes for entities, and sealed classes where inheritance is not expected.
4. **Every public method on Application use-case handlers must have XML doc comments.**
5. **No magic strings.** Use constants, enums, or strongly-typed IDs.
6. **Use `Result<T>` / `OneOf` pattern** for use-case outcomes instead of throwing exceptions for business rule violations.
7. **React components:** functional only, no class components. Co-locate styles in the component file using Tailwind. Extract to a custom hook if a component has more than one `useEffect`.
8. **Native mobile screens** (Jetpack Compose on Android, SwiftUI on iOS) mirror the web screens in structure; share no UI code, and keep request/response models aligned with the `Sendify.Shared` DTOs.
9. **All DB queries go through repositories defined in Application and implemented in Infrastructure.**
10. **Never expose internal entity IDs as sequential integers.** Use UUIDs everywhere.

---

## 16. Definition of Done

A feature is **Done** when:

- [ ] BDD feature file written and all scenarios pass
- [ ] Unit tests written and passing (coverage targets met)
- [ ] Integration / E2E tests written and passing
- [ ] Review requested when a reviewer is available; the repo owner may merge without a second reviewer when none is available
- [ ] CI checks green
- [ ] Documentation updated. A change to a decision, a setup step, or the data model includes the matching ADR or guide, and [docs/architecture/README.md](../architecture/README.md) is current
- [ ] No new compiler warnings introduced
- [ ] Deployed to staging and smoke-tested
- [ ] PR linked to issue and issue closed

---
