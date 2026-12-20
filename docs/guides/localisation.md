# Localisation and internationalisation

This page holds locales, city names, phone numbers, dates, and currency from `AGENTS.md` (§14). The locale and phone-country decision is [ADR 0016](../architecture/adr-0016-locales-and-phone-countries.md). Open questions, including #7, #8, #9, and #10, are in [roadmap](roadmap.md).

## 14. Localisation & Internationalisation

### 14.1 Supported Locales at v1

The launch is not limited to Azerbaijan. The web app reads the browser or system language list and uses the first supported locale. English is the fallback when none match. Translations other than English still need a native-speaker review before launch (Open Question #7).

|Locale code|Language|Script|Direction|Priority|
|---|---|---|---|---|
|`en`|English|Latin|LTR|Fallback when no supported language matches|
|`az`|Azerbaijani|Latin (modern standard)|LTR|Launch locale|
|`ru`|Russian|Cyrillic|LTR|Launch locale|
|`uk`|Ukrainian|Cyrillic|LTR|Launch locale|
|`ka`|Georgian|Mkhedruli|LTR|Launch locale|
|`tr`|Turkish|Latin|LTR|Launch locale|
|`uz`|Uzbek|Latin|LTR|Launch locale|
|`tk`|Turkmen|Latin|LTR|Launch locale|
|`kk`|Kazakh|Cyrillic|LTR|Launch locale|

- **No RTL support required** at v1 (these locales are LTR).
- Azerbaijani **Cyrillic script is out of scope**; Latin only. Uzbek is Latin. Kazakh is Cyrillic.
- On the first visit, match the first supported language in the browser language list. A saved choice wins on later visits. Fall back to `en` only when the saved choice and the browser list have no supported language. Do not prefer Azerbaijani over the browser language.
- Users can override the locale in their profile settings at any time.
- All locale codes must conform to **BCP 47** (`en`, `en-US`, `az`, `az-AZ`, `ru`, `ru-RU`, `uk`, `uk-UA`, `ka`, `ka-GE`, `tr`, `tr-TR`, `uz`, `uz-UZ`, `tk`, `tk-TM`, `kk`, `kk-KZ`).

### 14.2 String Externalisation

**Backend (C#)**

- Use `IStringLocalizer<T>` and `IStringLocalizerFactory` throughout Application and API layers.
- Resource files: `Resources/` folder per project, named `{ClassName}.az.resx`, `{ClassName}.ru.resx` (English is the neutral/fallback, no suffix). Web catalogs exist for every launch locale. Backend `DomainErrors` resources are still English, Azerbaijani, and Russian.
- Never hardcode user-facing strings anywhere in C# code — not in exception messages, validation errors, or API responses.
- Validation error messages from FluentValidation must also be localised.

**Web (React)**

- Library: `i18next` + `react-i18next` + `i18next-browser-languagedetector`
- Translation files: `public/locales/{lang}/translation.json` for `en`, `az`, `ru`, `uk`, `ka`, `tr`, `uz`, `tk`, and `kk` (one file per language at MVP; split by namespace if file exceeds 300 keys)
- Use the `t('key')` hook exclusively; no string literals in JSX.
- Run `i18next-scanner` as a pre-commit hook to catch missing keys. That hook is not installed. Today `npm run lint` in `src/sendify-web` runs `scripts/check-locales.mjs`, and the web CI job fails when an English key is missing from another launch locale.

**Mobile — Android (Kotlin + Jetpack Compose)**

- Use Android string resources for every launch locale: `res/values/strings.xml` (English, fallback), plus `values-az`, `values-ru`, `values-uk`, `values-ka`, `values-tr`, `values-uz`, `values-tk`, and `values-kk`. Uzbek is Latin. Kazakh is Cyrillic.
- Read strings with `stringResource(R.string.key)` in composables; no string literals in UI code.
- Follow the device locale on first launch; apply the user's profile override via per-app language preferences (`AppCompatDelegate.setApplicationLocales`).

**Mobile — iOS (Swift + SwiftUI)**

- Use a String Catalog (`Localizable.xcstrings`) with `en` (development language / fallback) and the other launch locales: `az`, `ru`, `uk`, `ka`, `tr`, `uz` (Latin), `tk`, and `kk` (Cyrillic).
- Use `Text("key")` / `String(localized:)`; no hardcoded user-facing strings.
- Follow `Locale.current` on first launch; apply the user's profile override in-app.

**Telegram Bot**

- Detect language from Telegram's `LanguageCode` field on the `User` object. Use the first supported launch locale (`az`, `en`, `ru`, `uk`, `ka`, `tr`, `uz`, `tk`, `kk`). English is the fallback.
- Same `IStringLocalizer` backend infrastructure — bot is a hosted service in the same solution.

### 14.3 Azerbaijani-Specific Considerations

**Alphabet & special characters** Azerbaijani Latin uses characters outside standard ASCII. These must be handled correctly everywhere:

|Character|Name|Note|
|---|---|---|
|`Ə` / `ə`|Schwa|Very common; must not be stripped or replaced with `e`|
|`İ` / `ı`|Dotted / dotless I|`İ` is uppercase of `i`; `ı` is a separate letter — critical for case conversion|
|`Ö` / `ö`|O-umlaut|Shared with Turkish/German|
|`Ü` / `ü`|U-umlaut|Shared with Turkish/German|
|`Ğ` / `ğ`|Soft G||
|`Ç` / `ç`|C-cedilla||
|`Ş` / `ş`|S-cedilla||

Rules:

- **Never use `String.ToUpper()` / `ToLower()` without a culture argument** in any code that may touch Azerbaijani text. Always pass `new CultureInfo("az-AZ")` or `new CultureInfo("az-Latn-AZ")`.
- Database collation for city name columns: `az-Latn-AZ-x-icu` (PostgreSQL with ICU). Do not use the default `C` or `en-US` collation on these columns.
- Font: ensure the web and mobile apps load a font that includes the full Azerbaijani Latin character set (e.g. Inter, Roboto, or Noto Sans all qualify).

### 14.4 City Name Normalisation (Critical for Matching)

The matching algorithm does a string equality check on `fromCity` and `toCity`. Without normalisation, "Baku", "Bakı", "BAKU", and "bakı" will all fail to match each other.

**Normalisation pipeline (apply on write, before storing to DB):**

1. Trim leading/trailing whitespace
2. Collapse internal whitespace to single space
3. Apply title case using `az-AZ` culture (so `bakı` → `Bakı`, not `BakI`)
4. Store the normalised form; also store a **search key** that is NFD-normalised + diacritics stripped for fuzzy fallback only

**City name aliases table** — maintain a `CityAlias` table in the DB:

|canonical|alias|
|---|---|
|`Bakı`|`Baku`|
|`Bakı`|`Баку`|
|`Gəncə`|`Ganja`|
|`Gəncə`|`Gence`|
|`Sumqayıt`|`Sumgait`|
|`Lənkəran`|`Lankaran`|
|`Naxçıvan`|`Nakhchivan`|

The matching engine resolves both `fromCity` and `toCity` through the alias table before comparing. Expand this table collaboratively; it is a first-class piece of domain data, not a dev detail.

### 14.5 Phone Numbers

Phone sign-up is not limited to +994. The person enters a national number for a selected country. The client and the API send and store that number as **E.164**.

The web phone picker offers:

|Country|Region|Calling code|
|---|---|---|
|Azerbaijan|`AZ`|+994|
|Georgia|`GE`|+995|
|Kazakhstan|`KZ`|+7|
|Poland|`PL`|+48|
|Russia|`RU`|+7|
|Turkey|`TR`|+90|
|Turkmenistan|`TM`|+993|
|Ukraine|`UA`|+380|
|Uzbekistan|`UZ`|+998|

Poland is included with the countries that match the launch languages. English has no single country. A supported browser region selects the country; otherwise the UI language does. The screen sends E.164 for the selected country. `PhoneNumber.Parse` on the API accepts any valid libphonenumber value, including a number the picker does not offer.

Azerbaijan mobile numbers use the national prefixes 050, 051, 055, 060, 070, 077, and 099. An Azerbaijan number in E.164 is `+994XXXXXXXXX`. Other countries use their own national format through libphonenumber.

- Store that E.164 value **encrypted at rest**. OTP and contact deeplinks (WhatsApp, Telegram, SMS, Call, Email) need the real number, so the stored value must be reversible. A one-way hash cannot be decrypted and would break those flows.
- Show only the last 4 digits in the UI.
- Use `libphonenumber-csharp` (backend) and `libphonenumber-js` (web/React) for parsing, validation, and formatting
- Send OTP SMS to the decrypted E.164 number, and build contact deeplinks from that same value

### 14.6 Date, Time & Calendar

- **Storage:** always UTC (`DateTimeOffset` in C#, `timestamptz` in PostgreSQL)
- **Display timezone:** `Asia/Baku` (UTC+4, no DST) as the default for Azerbaijani users
- Allow users to override timezone in profile settings
- **Date format by locale:**
    - `az`: `dd.MM.yyyy` (e.g. `15.06.2025`)
    - `ru`: `dd.MM.yyyy`
    - `en`: `MM/dd/yyyy` (or `yyyy-MM-dd` in dense UI contexts)
- Use `Intl.DateTimeFormat` on the frontend; `CultureInfo`-aware formatting on the backend

### 14.7 Currency

- Primary currency: **AZN** (Azerbaijani Manat, symbol `₼`)
- Also accept: **USD**, **EUR**, **RUB** (traveler sets their preferred currency per trip)
- Store as `decimal(18,2)` + ISO 4217 code string in DB
- Display formatting: `₼ 20.00`, `$ 12.50` — client-side only, never format on the backend
- Do not perform currency conversion at MVP; display the traveler's stated currency as-is

### 14.8 Translation Workflow

- Source of truth language: **English** (all new strings added in English first)
- Translation memory tool: **Tolgee** (free self-hosted) or **Weblate** — pick one and add to Phase 0 setup
- `.resx` and `translation.json` files are auto-exported from the translation tool; do not edit them manually in PRs
- Add a CI check that fails the build if any translation key present in `en` is missing from another supported web locale

### 14.9 Content & UX Notes

- All marketing copy, onboarding text, and error messages must be reviewed by a native speaker of each launch language other than English before v1 launch. Open Question #7 tracks that review. English is the source language.
- Avoid idioms in English source strings — keep them literal so translation is unambiguous
- Right-to-left layout is **not** required at v1 but the CSS must not hard-code `left`/`right` directional properties — use logical properties (`margin-inline-start`, `padding-inline-end`) from day one so RTL can be added later without a rewrite

---
