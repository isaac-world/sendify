import { parsePhoneNumberFromString } from 'libphonenumber-js/max'

export const azerbaijanCallingCode = '+994'

export const otpCodeLength = 6
export const otpMaxAttempts = 3
export const otpMaxSendsPerHour = 3
export const otpLifetimeMinutes = 5

export type PhoneParseResult =
  | { ok: true; e164: string; last4: string }
  | { ok: false; code: 'phone.required' | 'phone.invalid' }

export function parseAzerbaijanPhone(input: string): PhoneParseResult {
  const trimmed = input.trim()
  if (trimmed.length === 0) {
    return { ok: false, code: 'phone.required' }
  }

  const parsed = parsePhoneNumberFromString(trimmed, 'AZ')
  if (!parsed?.isValid() || parsed.country !== 'AZ') {
    return { ok: false, code: 'phone.invalid' }
  }

  const e164 = parsed.number
  return { ok: true, e164, last4: e164.slice(-4) }
}
