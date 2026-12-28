import { describe, expect, it } from 'vitest'

import { isTripExpired } from './dates.ts'

describe('isTripExpired', () => {
  it('treats an expiresAt instant in the past as expired', () => {
    expect(isTripExpired('2026-12-03T20:00:00.000Z', new Date('2026-12-03T20:00:00.000Z'))).toBe(true)
    expect(isTripExpired('2026-12-03T20:00:00.000Z', new Date('2026-12-03T19:59:59.000Z'))).toBe(false)
  })

  it('does not treat an invalid expiresAt as expired', () => {
    expect(isTripExpired('not-a-date')).toBe(false)
  })
})
