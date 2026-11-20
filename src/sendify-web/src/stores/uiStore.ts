import { create } from 'zustand'

import i18n from '../i18n/index.ts'
import { fallbackLocale } from '../i18n/supportedLocales.ts'
import { applyTheme, persistTheme, readStoredTheme, type ThemeChoice } from '../theme/theme.ts'

type UiState = {
  locale: string
  theme: ThemeChoice
  setLocale: (locale: string) => void
  setTheme: (theme: ThemeChoice) => void
}

function currentLocale(): string {
  return i18n.resolvedLanguage ?? i18n.language ?? fallbackLocale
}

export const useUiStore = create<UiState>((set) => ({
  locale: currentLocale(),
  theme: readStoredTheme(),
  setLocale: (locale) => {
    void i18n.changeLanguage(locale)
  },
  setTheme: (theme) => {
    persistTheme(theme)
    applyTheme(theme)
    set({ theme })
  },
}))

function syncLocale(): void {
  useUiStore.setState({ locale: currentLocale() })
}

i18n.on('languageChanged', syncLocale)
i18n.on('initialized', syncLocale)
