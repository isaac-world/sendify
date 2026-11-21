# ADR 0012: Tailwind design tokens, following Material 3, the Apple HIG, and Fluent

- Status: Accepted
- Date: 2026-11-21
- Owner decision on the conventions: 2026-11-20
- Pull request: [#93](https://github.com/isaac-world/sendify/pull/93)

## Context

The web app needs one set of colors, type sizes, spacing, and control sizes. Later native apps should copy those numbers instead of inventing a second scale. The web stack already used Tailwind CSS 4. Pull request #93 wrote the numbers down and applied them to the shell and the sign-in screens.

## Decision

Visual decisions for the web app live in [docs/design/tokens.md](../design/tokens.md) and in `src/sendify-web/src/index.css` (`@theme`).

- Colors, type, a 4px spacing scale, radii, and a 48px minimum target are Tailwind tokens.
- The UI follows Google Material 3, the Apple Human Interface Guidelines, and Microsoft Fluent conventions. That is an owner decision from 20 November 2026.
- The top bar is 64px, in line with the Material 3 app bar. The 48px target meets the Material target and is above the 44pt minimum in the Apple HIG button guidance. The token note names those two sources for the sizes.
- The UI font is Inter, with Noto Sans Georgian for Georgian letters.
- Components are written in the app. `package.json` has Tailwind and does not depend on a component library.
- The same light and dark values are the source for a future Jetpack Compose Material 3 theme and a future SwiftUI theme. Those themes are not in the tree.

Theme storage is [ADR 0014](adr-0014-theme.md). Language names in the menu are [ADR 0013](adr-0013-language-endonyms.md).

## Alternatives considered

- A component library (a pre-built set of buttons, menus, and fields). Not added. The screens use Tailwind tokens and components in `src/sendify-web`.
- A second color scale for the native apps. Not the plan. The token note says those apps should copy this scale when they are built.

## Consequences

- A color or size change updates `docs/design/tokens.md` and `index.css` in the same pull request.
- Native theme files do not exist yet. Copying the tokens is future work.
