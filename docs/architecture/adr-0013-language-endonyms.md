# ADR 0013: Language names are endonyms

- Status: Accepted
- Date: 2026-11-21
- Pull request: [#93](https://github.com/isaac-world/sendify/pull/93)

## Context

The language menu has to stay understandable after the person switches language. A name that is translated into the current language changes as soon as they pick a new one. The W3C note cited in [docs/design/tokens.md](../design/tokens.md) says to name each language in that language, and not to use a flag as the only label.

## Decision

The menu reads the name from `localeEndonyms` in `src/sendify-web/src/locales.ts`. Those strings do not go through `t()`, so they stay the same in every UI language.

| Code | Name shown |
| --- | --- |
| `en` | English |
| `az` | Azərbaycan |
| `ru` | Русский |
| `uk` | Українська |
| `ka` | ქართული |
| `tr` | Türkçe |
| `uz` | Oʻzbekcha |
| `tk` | Türkmen |
| `kk` | Қазақша |

The Uzbek string uses U+02BB in `Oʻzbekcha`, matching the source file. The menu has no flags.

The saved choice is still `sendify.locale`. Which codes exist is [ADR 0016](adr-0016-locales-and-phone-countries.md).

## Alternatives considered

- Translating each language name into the current UI language. That is what the locale catalogs did before pull request #93. The menu no longer uses those catalog strings for the names.
- Flags as the label. The token note says not to use a flag as the only label. The control uses a globe icon and the endonym.

## Consequences

- A new launch locale adds a code, a catalog, and an endonym in `localeEndonyms`. The endonym is the name speakers of that language use.
- Translation review (Open Question #7) still applies to sentences in the catalogs. The endonyms are a fixed list, not a sentence to translate.
