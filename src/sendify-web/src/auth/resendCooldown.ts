import { useEffect, useState } from 'react'

export const resendCooldownSeconds = 30

/** Whole seconds left before another code can be requested from this screen. */
export function secondsRemaining(
  startedAtMs: number,
  nowMs: number,
  cooldownSeconds = resendCooldownSeconds,
): number {
  if (!Number.isFinite(startedAtMs) || !Number.isFinite(nowMs)) {
    return cooldownSeconds
  }

  const elapsed = Math.floor((nowMs - startedAtMs) / 1000)
  return Math.max(0, cooldownSeconds - elapsed)
}

/**
 * Counts down `lengthSeconds` one second at a time.
 * `resetKey` starts the wait again (a successful resend).
 * The displayed value is derived when `resetKey` changes so the effect only talks to the timer.
 */
export function useSecondCountdown(lengthSeconds: number, resetKey: number): number {
  const [state, setState] = useState({ resetKey, left: lengthSeconds })
  const left = state.resetKey === resetKey ? state.left : lengthSeconds

  useEffect(() => {
    const timer = window.setInterval(() => {
      setState((current) => {
        const value = current.resetKey === resetKey ? current.left : lengthSeconds
        return { resetKey, left: value <= 1 ? 0 : value - 1 }
      })
    }, 1000)
    return () => {
      window.clearInterval(timer)
    }
  }, [lengthSeconds, resetKey])

  return left
}
