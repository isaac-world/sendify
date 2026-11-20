import { supportedLocales, type SupportedLocale } from './i18n/supportedLocales.ts'

/** Endonyms stay in this table so they do not change with the UI language. */
export const localeEndonyms: Record<SupportedLocale, string> = {
  en: 'English',
  az: 'Azərbaycan',
  ru: 'Русский',
  uk: 'Українська',
  ka: 'ქართული',
  tr: 'Türkçe',
  uz: 'Oʻzbekcha',
  tk: 'Türkmen',
  kk: 'Қазақша',
}

export const localeChoices = supportedLocales.map((code) => ({
  code,
  endonym: localeEndonyms[code],
}))
