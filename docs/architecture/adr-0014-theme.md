# ADR 0014: Light, dark, and system theme

- Status: Accepted
- Date: 2026-11-21
- Pull request: [#93](https://github.com/isaac-world/sendify/pull/93)

## Context

The shell and the sign-in screens need a light appearance and a dark appearance. Some people want the app to follow the operating system. The choice has to survive a reload.

## Decision

The theme control stores one of `system`, `light`, or `dark` in `localStorage` under `sendify.theme`.

- The default, and the value used when storage is empty or unavailable, is `system`.
- `system` follows `prefers-color-scheme`. `light` and `dark` stay on that choice.
- The resolved scheme sets `color-scheme` to `light` or `dark` and toggles the `dark` class on the document element. Dark colors are the overrides in `src/sendify-web/src/index.css`.
- The control is a listbox on the trailing side of the app bar. On the sign-in screens it stays next to the logo and the language menu.

The color values are in [ADR 0012](adr-0012-tailwind-design-tokens.md).

## Alternatives considered

- A light appearance only. Not the current app. Dark colors and the system choice shipped in pull request #93.
- Storing the theme on the user record. Not done. The choice is local to this browser. There is no theme field in the API.

## Consequences

- Another browser, or a cleared `localStorage`, follows the system until the person chooses again.
- A new screen uses the same tokens so it picks up light and dark without a second palette.
- The native apps do not have this control yet. The token note says their themes should include a system choice plus an explicit light or dark choice.
