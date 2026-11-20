import { describe, expect, it } from 'vitest'

import { resendCooldownSeconds, secondsRemaining } from './resendCooldown.ts'

describe('secondsRemaining', () => {
  it('waits 30 seconds and then allows another send', () => {
    const started = 1_000
    expect(resendCooldownSeconds).toBe(30)
    expect(secondsRemaining(started, started)).toBe(30)
    expect(secondsRemaining(started, started + 29_000)).toBe(1)
    expect(secondsRemaining(started, started + 30_000)).toBe(0)
    expect(secondsRemaining(started, started + 45_000)).toBe(0)
  })
})
