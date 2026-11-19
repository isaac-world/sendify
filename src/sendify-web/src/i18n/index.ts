import i18n from 'i18next'
import LanguageDetector from 'i18next-browser-languagedetector'
import { initReactI18next } from 'react-i18next'

import az from '../../public/locales/az/translation.json'
import en from '../../public/locales/en/translation.json'
import ka from '../../public/locales/ka/translation.json'
import kk from '../../public/locales/kk/translation.json'
import ru from '../../public/locales/ru/translation.json'
import tk from '../../public/locales/tk/translation.json'
import tr from '../../public/locales/tr/translation.json'
import uk from '../../public/locales/uk/translation.json'
import uz from '../../public/locales/uz/translation.json'
import {
  fallbackLocale,
  localeStorageKey,
  readNavigatorLanguages,
  readStoredLocale,
  resolveInitialLocale,
  supportedLocales,
} from './supportedLocales.ts'

export { fallbackLocale, localeStorageKey, supportedLocales }

const catalogs = { en, az, ru, uk, ka, tr, uz, tk, kk }

const initialLocale = resolveInitialLocale({
  stored: readStoredLocale(),
  navigatorLanguages: readNavigatorLanguages(),
})

void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources: Object.fromEntries(
      supportedLocales.map((code) => [code, { translation: catalogs[code] }]),
    ),
    lng: initialLocale,
    fallbackLng: fallbackLocale,
    supportedLngs: [...supportedLocales],
    nonExplicitSupportedLngs: true,
    load: 'languageOnly',
    ns: ['translation'],
    defaultNS: 'translation',
    detection: {
      order: ['localStorage', 'navigator'],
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
