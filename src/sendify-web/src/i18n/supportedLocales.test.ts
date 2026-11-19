import { describe, expect, it } from 'vitest'

import i18n, { fallbackLocale, supportedLocales } from './index.ts'
import { resolveInitialLocale } from './supportedLocales.ts'

describe('resolveInitialLocale', () => {
  it('keeps a saved supported language ahead of the browser list', () => {
    expect(resolveInitialLocale({ stored: 'az', navigatorLanguages: ['en-US', 'en'] })).toBe('az')
    expect(resolveInitialLocale({ stored: 'uk-UA', navigatorLanguages: ['en'] })).toBe('uk')
  })

  it('matches the first supported language in the browser list', () => {
    expect(resolveInitialLocale({ stored: null, navigatorLanguages: ['en-US', 'az'] })).toBe('en')
    expect(resolveInitialLocale({ stored: null, navigatorLanguages: ['uk-UA', 'en-US'] })).toBe('uk')
    expect(resolveInitialLocale({ stored: null, navigatorLanguages: ['ka-GE'] })).toBe('ka')
    expect(resolveInitialLocale({ stored: null, navigatorLanguages: ['tr-TR'] })).toBe('tr')
    expect(resolveInitialLocale({ stored: null, navigatorLanguages: ['uz-Latn-UZ'] })).toBe('uz')
    expect(resolveInitialLocale({ stored: null, navigatorLanguages: ['tk-TM'] })).toBe('tk')
    expect(resolveInitialLocale({ stored: null, navigatorLanguages: ['kk-KZ'] })).toBe('kk')
    expect(resolveInitialLocale({ stored: null, navigatorLanguages: ['ru-RU', 'en'] })).toBe('ru')
  })

  it('falls back to English when nothing in the list is supported', () => {
    expect(resolveInitialLocale({ stored: null, navigatorLanguages: ['de-DE', 'fr'] })).toBe('en')
    expect(resolveInitialLocale({ stored: 'fr', navigatorLanguages: [] })).toBe('en')
    expect(resolveInitialLocale({ stored: '   ', navigatorLanguages: ['de'] })).toBe('en')
  })

  it('skips an unsupported saved value and continues with the browser list', () => {
    expect(resolveInitialLocale({ stored: 'de', navigatorLanguages: ['az-AZ', 'en'] })).toBe('az')
  })
})

describe('i18n fallback', () => {
  it('uses English as the fallback and accepts every launch locale', () => {
    expect(fallbackLocale).toBe('en')
    expect(i18n.options.fallbackLng).toEqual(['en'])
    expect(i18n.options.supportedLngs).toEqual(expect.arrayContaining([...supportedLocales]))
  })
})
