# ADR 0004: Web app first, then the Telegram bot, then two native apps

- Status: Accepted
- Date: 2026-11-10
- Pull requests: [#81](https://github.com/isaac-world/sendify/pull/81), [#91](https://github.com/isaac-world/sendify/pull/91)

## Context

v1 is the web app. People in the launch countries can use a phone browser before a store listing exists. `AGENTS.md` keeps the Telegram bot in Phase 4 and the native apps in Phase 5, after the bot. Staging and the v1.0 release do not wait for the native apps.

## Decision

The shipping order is:

1. **Web app** (`src/sendify-web`), which is v1. React, TypeScript, Vite, Tailwind CSS 4 (`tailwindcss` and `@tailwindcss/vite`), Zustand, React Router, TanStack Query, and i18next. Node.js 22 or newer.
2. **Telegram bot** (`src/Sendify.Bot`), planned before the native apps. The project is a Worker that stays running. It has no Telegram features yet. The `Telegram.Bot` package is not referenced.
3. **Android**, Kotlin and Jetpack Compose, in `src/sendify-android/`. That folder is not in the tree.
4. **iOS**, Swift and SwiftUI, in `src/sendify-ios/`. That folder is not in the tree.

The two native apps are separate codebases. They share no UI code with the web app or with each other. Each keeps its own models aligned with `Sendify.Shared`. Both call `/api/v1/`. `AGENTS.md` says no cross-platform framework.

The web shell that is in the tree today covers language, theme, the API client, and phone sign-in. Trip and send-request screens are placeholders.

## Alternatives considered

- Shipping Android and iOS inside v1. Not the plan. Phases 6 and 7 take the web app to staging and production without those apps.
- One shared mobile UI. Not the plan. `AGENTS.md` asks for two native apps and no cross-platform framework. The repository has no .NET MAUI project, and no issue or commit adds or removes one.
- Building the Telegram bot before the web app. Not the plan. The bot stays after the web MVP and before the native apps.

## Consequences

- A change to a shared JSON field needs a matching change in `Sendify.Shared`, the web client, and, later, the Kotlin and Swift models.
- Bot commands, webhooks, and the native screens are still to be built. Do not describe them as available.
- Visual numbers for the later native themes are recorded in [Design tokens](../design/tokens.md). Those themes are not in the tree.
