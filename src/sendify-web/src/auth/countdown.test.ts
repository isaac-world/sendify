import { describe, expect, it } from 'vitest'

import { formatRemaining } from './countdown.ts'

const expiresAt = '2026-06-15T12:05:00.000Z'
const base = Date.parse('2026-06-15T12:00:00.000Z')

describe('formatRemaining', () => {
  it('shows five minutes when the code has just been sent', () => {
    expect(formatRemaining(expiresAt, base)).toEqual({ expired: false, time: '5:00' })
  })

  it('rounds up partial seconds', () => {
    expect(formatRemaining(expiresAt, base + 1500)).toEqual({ expired: false, time: '4:59' })
  })

  it('expires at the deadline', () => {
    expect(formatRemaining(expiresAt, Date.parse(expiresAt))).toEqual({ expired: true, time: '0:00' })
  })

  it('expires when the timestamp cannot be read', () => {
    expect(formatRemaining('not-a-date', base)).toEqual({ expired: true, time: '0:00' })
  })
})
