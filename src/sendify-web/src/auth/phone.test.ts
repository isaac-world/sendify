import { describe, expect, it } from 'vitest'

import { defaultPhoneCountry, parsePhone, phoneCountries } from './phone.ts'

describe('parsePhone', () => {
  it.each(['+994501234567', '0501234567', '0511234567', '0551234567', '0601234567', '0701234567', '0771234567', '0991234567', '050 123 45 67'])(
    'accepts an Azerbaijan number %s',
    (input) => {
      const parsed = parsePhone(input, 'AZ')
      expect(parsed.ok).toBe(true)
      if (parsed.ok) {
        expect(parsed.e164).toMatch(/^\+994\d{9}$/)
        expect(parsed.e164.endsWith(parsed.last4)).toBe(true)
        expect(parsed.last4).toHaveLength(4)
      }
    },
  )

  it('keeps the canonical E.164 value and the last 4 digits', () => {
    expect(parsePhone('+994501234567', 'AZ')).toEqual({ ok: true, e164: '+994501234567', last4: '4567' })
  })

  it.each([
    ['PL', '512345678', '+48512345678', '5678'],
    ['RU', '9123456789', '+79123456789', '6789'],
    ['UA', '501234567', '+380501234567', '4567'],
    ['GE', '555123456', '+995555123456', '3456'],
    ['TR', '5321234567', '+905321234567', '4567'],
    ['UZ', '901234567', '+998901234567', '4567'],
    ['TM', '65123456', '+99365123456', '3456'],
    ['KZ', '7011234567', '+77011234567', '4567'],
  ] as const)('accepts %s %s as %s', (country, input, e164, last4) => {
    expect(parsePhone(input, country)).toEqual({ ok: true, e164, last4 })
  })

  it('offers Poland and every country that has a launch language', () => {
    expect(phoneCountries.map((country) => country.code)).toEqual(['AZ', 'GE', 'KZ', 'PL', 'RU', 'TM', 'TR', 'UA', 'UZ'])
  })

  it.each(['', '   '])('requires a number for %j', (input) => {
    expect(parsePhone(input, 'PL')).toEqual({ ok: false, code: 'phone.required' })
  })

  it('requires a country before a number', () => {
    expect(parsePhone('512345678', '')).toEqual({ ok: false, code: 'phone.country_required' })
  })

  it.each(['not-a-phone', '123', '+9945012345'])('rejects %s', (input) => {
    expect(parsePhone(input, 'AZ')).toEqual({ ok: false, code: 'phone.invalid' })
  })

  it('rejects a number that belongs to a different country than the one selected', () => {
    expect(parsePhone('+994501234567', 'PL')).toEqual({ ok: false, code: 'phone.invalid' })
    expect(parsePhone('7011234567', 'RU')).toEqual({ ok: false, code: 'phone.invalid' })
  })
})

describe('defaultPhoneCountry', () => {
  it('uses a supported browser region before the UI language', () => {
    expect(defaultPhoneCountry({ locale: 'en', navigatorLanguages: ['pl-PL', 'en-US'] })).toBe('PL')
    expect(defaultPhoneCountry({ locale: 'az', navigatorLanguages: ['uk-UA'] })).toBe('UA')
  })

  it('uses the UI language when the browser region is not a sign-in country', () => {
    expect(defaultPhoneCountry({ locale: 'ka', navigatorLanguages: ['en-US'] })).toBe('GE')
    expect(defaultPhoneCountry({ locale: 'kk-KZ', navigatorLanguages: ['en'] })).toBe('KZ')
  })

  it('leaves the country empty for English when the browser region is not supported', () => {
    expect(defaultPhoneCountry({ locale: 'en', navigatorLanguages: ['en-US', 'en'] })).toBe('')
    expect(defaultPhoneCountry({ locale: 'en', navigatorLanguages: [] })).toBe('')
  })
})
