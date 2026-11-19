import { parsePhoneNumberFromString } from 'libphonenumber-js/max'

import { languageCode } from '../i18n/supportedLocales.ts'

export const otpCodeLength = 6
export const otpMaxAttempts = 3
export const otpMaxSendsPerHour = 3
export const otpLifetimeMinutes = 5

/** Countries offered on the phone screen: launch-language countries, plus Poland. */
export const phoneCountries = [
  { code: 'AZ', callingCode: '+994', locale: 'az' },
  { code: 'GE', callingCode: '+995', locale: 'ka' },
  { code: 'KZ', callingCode: '+7', locale: 'kk' },
  { code: 'PL', callingCode: '+48', locale: null },
  { code: 'RU', callingCode: '+7', locale: 'ru' },
  { code: 'TM', callingCode: '+993', locale: 'tk' },
  { code: 'TR', callingCode: '+90', locale: 'tr' },
  { code: 'UA', callingCode: '+380', locale: 'uk' },
  { code: 'UZ', callingCode: '+998', locale: 'uz' },
] as const

export type PhoneCountry = (typeof phoneCountries)[number]['code']

const countryByLocale = Object.fromEntries(
  phoneCountries.flatMap((country) => (country.locale ? [[country.locale, country.code]] : [])),
) as Partial<Record<string, PhoneCountry>>

export type PhoneParseResult =
  | { ok: true; e164: string; last4: string }
  | { ok: false; code: 'phone.country_required' | 'phone.required' | 'phone.invalid' }

export function isPhoneCountry(value: string): value is PhoneCountry {
  return phoneCountries.some((country) => country.code === value)
}

export function callingCodeFor(country: PhoneCountry): string {
  const match = phoneCountries.find((item) => item.code === country)
  return match?.callingCode ?? ''
}

export function parsePhone(input: string, country: string): PhoneParseResult {
  if (!isPhoneCountry(country)) {
    return { ok: false, code: 'phone.country_required' }
  }

  const trimmed = input.trim()
  if (trimmed.length === 0) {
    return { ok: false, code: 'phone.required' }
  }

  const parsed = parsePhoneNumberFromString(trimmed, country)
  if (!parsed?.isValid() || parsed.country !== country) {
    return { ok: false, code: 'phone.invalid' }
  }

  const e164 = parsed.number
  return { ok: true, e164, last4: e164.slice(-4) }
}

/**
 * The browser region wins when it is a supported country. Otherwise the UI
 * language selects its country. English has no country, so the person chooses.
 */
export function defaultPhoneCountry(input: {
  locale: string
  navigatorLanguages: readonly string[]
}): PhoneCountry | '' {
  for (const tag of input.navigatorLanguages) {
    const region = regionCode(tag)
    if (region && isPhoneCountry(region)) {
      return region
    }
  }

  const fromLocale = countryByLocale[languageCode(input.locale) ?? '']
  return fromLocale ?? ''
}

function regionCode(tag: string): string | null {
  const parts = tag
    .trim()
    .split('-')
    .filter((part) => part.length > 0)
  for (let index = parts.length - 1; index >= 1; index -= 1) {
    const part = parts[index]
    if (part && /^[A-Za-z]{2}$/.test(part)) {
      return part.toUpperCase()
    }
  }

  return null
}
