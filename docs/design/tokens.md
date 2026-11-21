# Design tokens

Shared visual decisions for the Sendify web app (`src/sendify-web`). The same numbers are the source for the future Jetpack Compose Material 3 theme and the SwiftUI theme. Those native themes are not in this change. They should copy these light and dark values instead of inventing a second scale.

The light brand green stays `#0f6b4c`. Dark mode uses the same hue, lifted so text and the filled button stay readable on the dark paper.

## Color

The app follows the system setting until the person chooses Light or Dark. The choice is stored as `sendify.theme` (`system`, `light`, or `dark`). `color-scheme` is set to `light` or `dark` so native controls and scrollbars match.

Dark text and control labels meet WCAG 2.2 AA (4.5:1). Dark borders and the filled button meet the 3:1 boundary contrast. Ratios below are against `paper`, except `accent-ink`, which is against `accent`.

| Token | Light | Dark | Use |
| --- | --- | --- | --- |
| `ink` | `#1c1917` | `#f4f1ea` | Text and focus ring. Dark pair 15.5:1 |
| `paper` | `#f4f1ea` | `#1c1917` | Page and control background |
| `line` | `#ddd4c7` | `#726b62` | Borders, dividers, and menu hover. Dark pair 3.3:1 |
| `accent` | `#0f6b4c` | `#14a064` | Filled primary button and accent text. Dark text pair 5.2:1 |
| `accent-ink` | `#f7fffb` | `#1c1917` | Label on a filled primary button. Dark pair 5.2:1 |
| `danger` | `#9f1239` | `#fb7185` | Errors. Dark pair 6.5:1 |
| `support` | `#57534e` | `#a8a29e` | Secondary text (hints, limits). Neutral, not a second brand color. Dark pair 6.9:1 |

The Jetpack Compose Material 3 `ColorScheme` and the SwiftUI color assets will mirror this light set and this dark set, including a system choice plus an explicit light or dark choice.

## Type

Three steps. Fields use the body size so mobile browsers do not zoom the page on focus.

| Token | Size | Line height | Weight | Use |
| --- | --- | --- | --- | --- |
| `title` | 28px | 1.25 | 600 | Page title |
| `body` | 16px | 1.5 | 400 | Sentences, fields, menu options |
| `label` | 14px | 1.25 | 600 | Buttons, field labels, navigation |

The UI font is Inter, with Noto Sans Georgian for Georgian letters. Both cover the launch scripts (Latin, Cyrillic, Mkhedruli).

## Spacing

The spacing scale is 4px (`--spacing: 4px`).

| Step | Size |
| --- | --- |
| 1 | 4px |
| 2 | 8px |
| 3 | 12px |
| 4 | 16px |
| 6 | 24px |
| 8 | 32px |

The top bar is 64px tall (16 × 4px), in line with the Material 3 app bar.

## Radius

| Token | Value | Use |
| --- | --- | --- |
| `field` | 12px | Text fields, selects, menus |
| `button` | 20px | Buttons, navigation links, icon buttons |

## Touch target

| Token | Value | Use |
| --- | --- | --- |
| `target` | 48px | Minimum height and icon-button size |

48px meets the Material target and is above the 44pt minimum in the Apple HIG button guidance.

## Components that use the tokens

- One theme listbox and one language listbox on the trailing side of the app bar. Theme choices are System, Light, and Dark. Each language uses its own name (endonym). No flags.
- On narrow viewports the Home / About / Dashboard links collapse into one menu so the bar stays a single row. The theme and language controls stay icon buttons there so the row does not wrap.
- Sign-in screens keep the logo, the theme control, and the language menu only.
- The phone country and number fields share height, radius, and border. From a 600px-wide viewport they sit side by side, with the calling code as a prefix.
- The verification code stays one field (`type=text`, `inputMode=numeric`, `autocomplete=one-time-code`, 6 characters, at least 16px type). Resend waits 30 seconds on this screen. The server still allows 3 codes per hour.

## Sources

- [Material 3 app bars](https://m3.material.io/components/app-bars/guidelines) — one compact top bar, navigation and trailing actions.
- [Apple Human Interface Guidelines: Buttons](https://developer.apple.com/design/human-interface-guidelines/buttons) — a filled button for the primary action, and a comfortable tap target.
- [W3C: Using `<select>` to link to localized content](https://www.w3.org/International/questions/qa-navigation-select.en.html) — name each language in that language, and do not use flags as the only label.
- [Chrome: SMS OTP form best practices](https://developer.chrome.com/docs/modern-web-guidance/guides/forms/sms-otp-form) — one code field, `autocomplete="one-time-code"`, numeric keypad, text at least 16px.
