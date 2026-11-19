export const localeStorageKey = 'sendify.locale'

/** Used only when the saved choice and the browser language list have no supported match. */
export const fallbackLocale = 'en'

/**
 * Languages the web app can show. Detection walks the browser list in the
 * user's order and picks the first code in this set. English is not ranked
 * above the others; it is the fallback.
 */
export const supportedLocales = ['en', 'az', 'ru', 'uk', 'ka', 'tr', 'uz', 'tk', 'kk'] as const

export type SupportedLocale = (typeof supportedLocales)[number]

export function languageCode(tag: string | null | undefined): string | null {
  if (typeof tag !== 'string') {
    return null
  }

  const primary = tag.trim().toLowerCase().split('-')[0]
  return primary.length > 0 ? primary : null
}

export function isSupportedLocale(code: string | null): code is SupportedLocale {
  return code !== null && (supportedLocales as readonly string[]).includes(code)
}

export function resolveInitialLocale(input: {
  stored: string | null
  navigatorLanguages: readonly string[]
}): SupportedLocale {
  const stored = languageCode(input.stored)
  if (isSupportedLocale(stored)) {
    return stored
  }

  for (const tag of input.navigatorLanguages) {
    const code = languageCode(tag)
    if (isSupportedLocale(code)) {
      return code
    }
  }

  return fallbackLocale
}

export function readNavigatorLanguages(): readonly string[] {
  if (typeof navigator === 'undefined') {
    return []
  }

  if (navigator.languages.length > 0) {
    return navigator.languages
  }

  return navigator.language ? [navigator.language] : []
}

export function readStoredLocale(): string | null {
  try {
    return localStorage.getItem(localeStorageKey)
  } catch {
    return null
  }
}
