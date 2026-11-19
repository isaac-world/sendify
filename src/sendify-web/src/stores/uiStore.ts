import { create } from 'zustand'

import i18n from '../i18n/index.ts'
import { fallbackLocale } from '../i18n/supportedLocales.ts'

type UiState = {
  locale: string
  setLocale: (locale: string) => void
}

function currentLocale(): string {
  return i18n.resolvedLanguage ?? i18n.language ?? fallbackLocale
}

export const useUiStore = create<UiState>(() => ({
  locale: currentLocale(),
  setLocale: (locale) => {
    void i18n.changeLanguage(locale)
  },
}))

function syncLocale(): void {
  useUiStore.setState({ locale: currentLocale() })
}

i18n.on('languageChanged', syncLocale)
i18n.on('initialized', syncLocale)
