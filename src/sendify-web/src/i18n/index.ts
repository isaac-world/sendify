import i18n from 'i18next'
import LanguageDetector from 'i18next-browser-languagedetector'
import { initReactI18next } from 'react-i18next'

import az from '../../public/locales/az/translation.json'
import en from '../../public/locales/en/translation.json'
import ru from '../../public/locales/ru/translation.json'

export const localeStorageKey = 'sendify.locale'
export const defaultLocale = 'az'
export const supportedLocales = ['az', 'en', 'ru'] as const

void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources: {
      az: { translation: az },
      en: { translation: en },
      ru: { translation: ru },
    },
    fallbackLng: defaultLocale,
    supportedLngs: [...supportedLocales],
    nonExplicitSupportedLngs: true,
    load: 'languageOnly',
    ns: ['translation'],
    defaultNS: 'translation',
    detection: {
      order: ['localStorage'],
      caches: ['localStorage'],
      lookupLocalStorage: localeStorageKey,
    },
    interpolation: {
      escapeValue: false,
    },
    react: {
      useSuspense: false,
    },
  })

export default i18n
