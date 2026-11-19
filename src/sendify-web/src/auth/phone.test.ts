import { describe, expect, it } from 'vitest'

import { parseAzerbaijanPhone } from './phone.ts'

describe('parseAzerbaijanPhone', () => {
  it.each(['+994501234567', '0501234567', '0511234567', '0551234567', '0601234567', '0701234567', '0771234567', '0991234567', '050 123 45 67'])(
    'accepts %s',
    (input) => {
      const parsed = parseAzerbaijanPhone(input)
      expect(parsed.ok).toBe(true)
      if (parsed.ok) {
        expect(parsed.e164).toMatch(/^\+994\d{9}$/)
        expect(parsed.e164.endsWith(parsed.last4)).toBe(true)
        expect(parsed.last4).toHaveLength(4)
      }
    },
  )

  it('keeps the canonical E.164 value and the last 4 digits', () => {
    const parsed = parseAzerbaijanPhone('+994501234567')
    expect(parsed).toEqual({ ok: true, e164: '+994501234567', last4: '4567' })
  })

  it.each(['', '   '])('requires a number for %j', (input) => {
    expect(parseAzerbaijanPhone(input)).toEqual({ ok: false, code: 'phone.required' })
  })

  it.each(['not-a-phone', '123', '+9945012345', '+12025550123'])('rejects %s', (input) => {
    expect(parseAzerbaijanPhone(input)).toEqual({ ok: false, code: 'phone.invalid' })
  })
})
