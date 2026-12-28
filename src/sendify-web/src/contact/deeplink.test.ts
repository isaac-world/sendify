import { describe, expect, it } from 'vitest'

import { isAllowedContactDeeplink } from './deeplink.ts'

describe('contact deeplink', () => {
  it('accepts the schemes used by traveler contact channels', () => {
    expect(isAllowedContactDeeplink('https://wa.me/48512345678')).toBe(true)
    expect(isAllowedContactDeeplink('https://t.me/+48512345678')).toBe(true)
    expect(isAllowedContactDeeplink('tel:+48512345678')).toBe(true)
    expect(isAllowedContactDeeplink('sms:+48512345678')).toBe(true)
    expect(isAllowedContactDeeplink('mailto:traveler@example.com')).toBe(true)
    expect(isAllowedContactDeeplink('tg://resolve?phone=48512345678')).toBe(true)
  })

  it('rejects javascript, data, and malformed values', () => {
    expect(isAllowedContactDeeplink('javascript:alert(1)')).toBe(false)
    expect(isAllowedContactDeeplink('data:text/html,hi')).toBe(false)
    expect(isAllowedContactDeeplink('not a url')).toBe(false)
    expect(isAllowedContactDeeplink('')).toBe(false)
  })
})
