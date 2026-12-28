import { readTelegramColorScheme, watchTelegramColorScheme } from '../telegram/webApp.ts'

export const themeStorageKey = 'sendify.theme'

export const themeChoices = ['system', 'light', 'dark'] as const

export type ThemeChoice = (typeof themeChoices)[number]

export type ColorScheme = 'light' | 'dark'

const darkSchemeQuery = '(prefers-color-scheme: dark)'

export function isThemeChoice(value: string | null): value is ThemeChoice {
  return value === 'system' || value === 'light' || value === 'dark'
}

export function readStoredTheme(): ThemeChoice {
  try {
    const stored = localStorage.getItem(themeStorageKey)
    if (isThemeChoice(stored)) {
      return stored
    }
  } catch {
    // Private mode can reject storage reads. Follow the system setting.
  }

  return 'system'
}

export function persistTheme(choice: ThemeChoice): void {
  try {
    localStorage.setItem(themeStorageKey, choice)
  } catch {
    // The choice still applies for this visit when storage is unavailable.
  }
}

export function prefersDarkScheme(): boolean {
  const telegramScheme = readTelegramColorScheme()
  if (telegramScheme) {
    return telegramScheme === 'dark'
  }

  if (typeof window.matchMedia !== 'function') {
    return false
  }

  try {
    return window.matchMedia(darkSchemeQuery).matches
  } catch {
    return false
  }
}

export function resolveColorScheme(choice: ThemeChoice, prefersDark: boolean): ColorScheme {
  if (choice === 'dark') {
    return 'dark'
  }
  if (choice === 'light') {
    return 'light'
  }
  return prefersDark ? 'dark' : 'light'
}

export function applyTheme(choice: ThemeChoice, prefersDark = prefersDarkScheme()): ColorScheme {
  const scheme = resolveColorScheme(choice, prefersDark)
  const root = document.documentElement
  root.dataset.theme = choice
  root.classList.toggle('dark', scheme === 'dark')
  root.style.colorScheme = scheme
  return scheme
}

export function watchSystemTheme(onChange: () => void): () => void {
  const stopTelegram = watchTelegramColorScheme(onChange)

  if (typeof window.matchMedia !== 'function') {
    return stopTelegram
  }

  let media: MediaQueryList
  try {
    media = window.matchMedia(darkSchemeQuery)
  } catch {
    return stopTelegram
  }

  const listener = () => {
    onChange()
  }
  media.addEventListener('change', listener)
  return () => {
    media.removeEventListener('change', listener)
    stopTelegram()
  }
}
