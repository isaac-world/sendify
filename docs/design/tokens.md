# Design tokens

Shared visual decisions for the Sendify web app (`src/sendify-web`). The same numbers are the source for the future Jetpack Compose Material 3 theme and the SwiftUI theme. Those native themes are not in this change. They should copy these light and dark values instead of inventing a second scale.

The single source of truth is [`design/tokens.json`](../../design/tokens.json) in the W3C Design Tokens format. The web app reads the generated CSS, not a second handwritten palette.

The palette is Parcel Pine. Light mode uses a warm-neutral canvas and a pine accent. Dark mode uses a neutral charcoal canvas, with no brown or green tint.

## Color

The app follows the system setting until the person chooses Light or Dark. The choice is stored as `sendify.theme` (`system`, `light`, or `dark`). `color-scheme` is set to `light` or `dark` so native controls and scrollbars match.

Contrast ratios below are against `canvas`, except `onAccent`, which is against `accent`. Body text and control labels need 4.5:1 for WCAG 2.2 AA. Large text and non-text graphics need 3:1.

| Token | Light | Dark | Use |
| --- | --- | --- | --- |
| `canvas` | `#F7F7F5` | `#101010` | Page background. Existing screens still call this `paper`. |
| `canvasDeep` | `#EFEFED` | `#0A0A0A` | Recessed page areas |
| `surface1` | `#FFFFFF` | `#181818` | Raised surfaces |
| `surface2` | `#F1F1EE` | `#222222` | Nested surfaces |
| `surface3` | `#E6E6E2` | `#2C2C2C` | Stronger nested surfaces |
| `line` | `#DFDFDA` | `#333333` | Dividers and control borders. Light 1.2:1, dark 1.5:1 against canvas |
| `ink` | `#161817` | `#F3F3F1` | Text and focus ring. Light 16.6:1, dark 17.1:1 |
| `muted` | `#59605C` | `#A3A3A0` | Secondary text. Existing screens still call this `support`. Light 6.0:1, dark 7.5:1 |
| `accent` | `#0B6B4F` | `#34C78F` | Filled primary button, accent text, and the Folded Pin field. Light 6.1:1, dark 8.8:1 |
| `onAccent` | `#FFFFFF` | `#081C14` | Label and mark stroke on accent. Existing screens still call this `accent-ink`. Light 6.5:1, dark 8.2:1 |
| `accent2` | `#1D5B96` | `#6BA8E5` | Secondary accent. Light 6.5:1, dark 7.6:1 |
| `accent3` | `#B36B00` | `#F0B24A` | Tertiary accent. Light 3.9:1 (large text and graphics), dark 10.1:1 |
| `success` | `#0E744B` | `#3DD696` | Success. Light 5.4:1, dark 10.2:1 |
| `warning` | `#9A5800` | `#F0B24A` | Warning. Light 5.2:1, dark 10.1:1 |
| `danger` | `#B4233C` | `#F26B82` | Errors. Light 6.0:1, dark 6.5:1 |
| `info` | `#1D5B96` | `#6BA8E5` | Information. Light 6.5:1, dark 7.6:1 |

`ink`, `muted`, `accent`, `onAccent`, `success`, `warning`, `danger`, and `info` meet 4.5:1 on `canvas` in both schemes. Light `accent3` meets 3:1 and is for large text or graphics. `line` is a quiet divider; the 3:1 control-boundary contrast is not met by this approved pair, so a focused field still uses the `ink` ring.

The Jetpack Compose Material 3 `ColorScheme` and the SwiftUI color assets will mirror this light set and this dark set, including a system choice plus an explicit light or dark choice.

## Type

Three steps. Fields use the body size so mobile browsers do not zoom the page on focus.

| Token | Size | Line height | Weight | Use |
| --- | --- | --- | --- | --- |
| `title` | 28px | 1.25 | 600 | Page title |
| `body` | 16px | 1.5 | 400 | Sentences, fields, menu options |
| `label` | 14px | 1.25 | 600 | Buttons, field labels, navigation |
| `navLabel` | 11px | — | — | Compact navigation label |

| Role | Family | Weights | Scripts |
| --- | --- | --- | --- |
| Display | Onest (`@fontsource/onest`) | 600, 700 | latin, latin-ext, cyrillic, cyrillic-ext |
| UI body | Inter (`@fontsource/inter`) | 400, 600 | latin, latin-ext, cyrillic, cyrillic-ext |
| Georgian UI | Noto Sans Georgian (`@fontsource/noto-sans-georgian`) | 400, 600 | Georgian |
| Mono | JetBrains Mono (`@fontsource/jetbrains-mono`) | 400, 500 | latin, latin-ext, cyrillic, cyrillic-ext |

The four families are SIL OFL-1.1 and self-hosted. Headings use Onest. Body text uses Inter, with Noto Sans Georgian for Georgian letters. Both UI faces cover the launch scripts (Latin, Cyrillic, Mkhedruli).

## Spacing

The spacing scale is 4px (`--spacing: 4px`).

| Step | Size |
| --- | --- |
| 1 | 4px |
| 2 | 8px |
| 3 | 12px |
| 4 | 16px |
| 5 | 20px |
| 6 | 24px |
| 8 | 32px |
| 10 | 40px |
| 12 | 48px |
| 16 | 64px |

The top bar is 64px tall (16 × 4px), in line with the Material 3 app bar.

## Size

| Token | Value | Use |
| --- | --- | --- |
| `touchMin` | 48px | Minimum height and icon-button size. Existing screens still call this `target`. |
| `icon` | 24px | Default icon box |
| `navLabel` | 11px | Compact navigation label |

48px meets the Material target and is above the 44pt minimum in the Apple HIG button guidance.

## Radius

| Token | Value | Use |
| --- | --- | --- |
| `xs` | 4px | Tight corners |
| `sm` | 8px | Small chips |
| `md` | 12px | Text fields, selects, menus. Existing screens still call this `field`. |
| `lg` | 16px | Buttons, navigation links, icon buttons. Existing screens still call this `button`. |
| `xl` | 24px | Large panels |
| `full` | 9999px | Pills and circular marks |

## Motion

| Token | Value | Use |
| --- | --- | --- |
| `fast` | 150ms | Control feedback |
| `normal` | 280ms | Ordinary transitions |
| `hero` | 420ms | Rare hero motion |
| `easeOut` | `cubic-bezier(0.33, 1, 0.68, 1)` | Default easing |

`@media (prefers-reduced-motion: reduce)` sets animation and transition durations to near zero.

## Folded Pin

The brand mark is Folded Pin, drawn in a `0 0 32 32` viewBox.

- The field is a rounded square with `rx="8"`, filled with `accent`.
- The pin is two strokes in `onAccent`: `M9 10.5 23 16 9 21.5l3.2-5.5z` at width 2 with round joins, and `M12.2 16H23` at width 1.8 with a round cap.
- The in-app mark uses the semantic `accent` and `onAccent` tokens, so it follows light and dark.
- `public/favicon.svg` uses the light pair `#0B6B4F` / `#FFFFFF`, and switches to `#34C78F` / `#081C14` when the browser reports `prefers-color-scheme: dark`.

## Regenerating and checking

From `src/sendify-web`:

```bash
npm run tokens:generate
npm run tokens:check
```

`tokens:generate` reads `../../design/tokens.json` and writes `src/styles/tokens.generated.css`. `tokens:check` fails when that file is missing or stale. `npm run lint` runs the same check.

Do not edit `tokens.generated.css` by hand. Change `design/tokens.json`, regenerate, and update this page in the same pull request.

## Components that use the tokens

- One theme listbox and one language listbox on the trailing side of the app bar. Theme choices are System, Light, and Dark. Each language uses its own name (endonym). No flags.
- On narrow viewports the Home / About / Dashboard links collapse into one menu so the bar stays a single row. The logo keeps the Folded Pin mark and hides the Sendify wordmark. The theme and language controls stay icon buttons there so the row does not wrap.
- Sign-in screens keep the logo, the theme control, and the language menu only.
- The phone country and number fields share height, radius, and border. From a 600px-wide viewport they sit side by side, with the calling code as a prefix.
- The verification code stays one field (`type=text`, `inputMode=numeric`, `autocomplete=one-time-code`, 6 characters, at least 16px type). Resend waits 30 seconds on this screen. The server still allows 3 codes per hour.

## Sources

- [Material 3 app bars](https://m3.material.io/components/app-bars/guidelines) — one compact top bar, navigation and trailing actions.
- [Apple Human Interface Guidelines: Buttons](https://developer.apple.com/design/human-interface-guidelines/buttons) — a filled button for the primary action, and a comfortable tap target.
- [W3C: Using `<select>` to link to localized content](https://www.w3.org/International/questions/qa-navigation-select.en.html) — name each language in that language, and do not use flags as the only label.
- [Chrome: SMS OTP form best practices](https://developer.chrome.com/docs/modern-web-guidance/guides/forms/sms-otp-form) — one code field, `autocomplete="one-time-code"`, numeric keypad, text at least 16px.
- [Design Tokens Community Group format](https://www.designtokens.org/tr/drafts/format/) — the shape of `design/tokens.json`.
