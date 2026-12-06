# ADR 0016: Launch locales and phone countries

- Status: Accepted
- Date: 2026-11-19
- Pull requests: [#91](https://github.com/isaac-world/sendify/pull/91), [#92](https://github.com/isaac-world/sendify/pull/92)

## Context

The launch is not limited to one country. The web app needs a fixed list of languages and a fixed list of countries on the phone screen. The API still has to accept a valid number from a country the picker does not show.

The locale list has been in `AGENTS.md` since the first project instructions. The phone-country list was implemented in the web app and written into `AGENTS.md` §14.5 on 2026-11-19. That section is now in [localisation](../guides/localisation.md).

## Decision

Web locales, in `supportedLocales`:

`en`, `az`, `ru`, `uk`, `ka`, `tr`, `uz`, `tk`, `kk`

- The first visit uses the first supported language in the browser list. A saved `sendify.locale` wins on the next visit. English (`en`) is the fallback when neither matches.
- Catalogs are `src/sendify-web/public/locales/{code}/translation.json`.
- `npm run lint` fails when a key in `en` is missing from another locale.
- There is no `pl` catalog. Whether to add a Polish UI locale is open. See Open Question #8 in [roadmap](../guides/roadmap.md).

Phone countries on the web picker, in `phoneCountries`:

| Country | Region | Calling code | Locale used when the browser region does not match |
| --- | --- | --- | --- |
| Azerbaijan | `AZ` | +994 | `az` |
| Georgia | `GE` | +995 | `ka` |
| Kazakhstan | `KZ` | +7 | `kk` |
| Poland | `PL` | +48 | none |
| Russia | `RU` | +7 | `ru` |
| Turkmenistan | `TM` | +993 | `tk` |
| Turkey | `TR` | +90 | `tr` |
| Ukraine | `UA` | +380 | `uk` |
| Uzbekistan | `UZ` | +998 | `uz` |

A supported browser region selects the country. Otherwise the UI language selects its country. English has no country, so the person chooses. `PhoneNumber.Parse` on the API accepts any valid libphonenumber value, including a country the picker does not offer.

The names in the language menu are [ADR 0013](adr-0013-language-endonyms.md).

## Alternatives considered

- A Polish UI locale. Not added. Poland is a phone country only. Open Question #8 tracks the locale.
- Limiting sign-up to +994. Not the rule. [Localisation](../guides/localisation.md) §14.5 and the picker include the countries above.
- Preferring Azerbaijani over the browser language. Not the rule. The browser list is checked in order, and English is only the fallback.

## Consequences

- An example on the English app, when the browser region does not pick a country, is: choose Poland and enter `512 345 678`. The request body uses `+48512345678`.
- Adding a language means a catalog, an endonym, the locale check, and this ADR. Adding a picker country means `phoneCountries` and this ADR.
- Translation review for every catalog other than English is Open Question #7. Kazakh is Cyrillic. Uzbek in the catalog is Latin. Azerbaijani Cyrillic is out of scope.
