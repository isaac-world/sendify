# ADR 0012: Tailwind design tokens, following Material 3, the Apple HIG, and Fluent

- Status: Accepted
- Date: 2026-11-21
- Updated: 2026-12-24
- Owner decision on the conventions: 2026-11-20
- Pull request: [#93](https://github.com/isaac-world/sendify/pull/93)

## Context

The web app needs one set of colors, type sizes, spacing, and control sizes. Later native apps should copy those numbers instead of inventing a second scale. The web stack already used Tailwind CSS 4. Pull request #93 wrote the numbers down and applied them to the shell and the sign-in screens.

On 24 December 2026 the owner approved the Parcel Pine palette, the Onest / Inter / Noto Sans Georgian / JetBrains Mono type stack, the Folded Pin mark, and `design/tokens.json` as the single source of truth.

## Decision

Visual decisions live in [`design/tokens.json`](../../design/tokens.json) in the W3C Design Tokens format. [docs/design/tokens.md](../design/tokens.md) records the same values, the contrast ratios, and how to regenerate the web CSS.

- A dependency-free script, `src/sendify-web/scripts/generate-tokens.mjs`, reads `design/tokens.json` and writes `src/sendify-web/src/styles/tokens.generated.css`. `src/sendify-web/src/index.css` imports that file. `npm run lint` runs the generator with `--check`.
- Colors, type, a 4px spacing scale, radii, motion, and a 48px minimum target come from those tokens.
- The UI follows Google Material 3, the Apple Human Interface Guidelines, and Microsoft Fluent conventions. That is an owner decision from 20 November 2026.
- The top bar is 64px, in line with the Material 3 app bar. The 48px target meets the Material target and is above the 44pt minimum in the Apple HIG button guidance. The token note names those two sources for the sizes.
- The display face is Onest. The UI face is Inter, with Noto Sans Georgian for Georgian letters. The mono face is JetBrains Mono. All four are SIL OFL-1.1 and self-hosted through `@fontsource`.
- The brand mark is Folded Pin: a rounded square in the accent color, with the pin paths in the on-accent color.
- Components are written in the app. `package.json` has Tailwind and does not depend on a component library.
- The same light and dark values are the source for a future Jetpack Compose Material 3 theme and a future SwiftUI theme. Those themes are not in the tree. A later generator can emit Compose and SwiftUI files from the same `design/tokens.json`.

Theme storage is [ADR 0014](adr-0014-theme.md). Language names in the menu are [ADR 0013](adr-0013-language-endonyms.md).

## Alternatives considered

- A component library (a pre-built set of buttons, menus, and fields). Not added. The screens use Tailwind tokens and components in `src/sendify-web`.
- A second color scale for the native apps. Not the plan. The token note says those apps should copy this scale when they are built.
- Keeping the hex values only in `index.css`. Not the current source. The JSON file is the source so the web generator, and later native generators, read one file.
- A tinted dark canvas. Not used. Dark mode is a neutral charcoal set, with no brown or green cast.

## Consequences

- A color, type, spacing, radius, or motion change updates `design/tokens.json`, regenerates the web CSS, and updates `docs/design/tokens.md` in the same pull request.
- Existing screens keep the earlier CSS names (`paper`, `support`, `accent-ink`, `field`, `button`, `target`) as aliases of the Parcel Pine tokens.
- Native theme files do not exist yet. Generating them from `design/tokens.json` is future work.
