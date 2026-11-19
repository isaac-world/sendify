export type RemainingTime = {
  expired: boolean
  time: string
}

export function formatRemaining(expiresAtIso: string, nowMs: number): RemainingTime {
  const expiresAt = Date.parse(expiresAtIso)
  if (Number.isNaN(expiresAt) || expiresAt <= nowMs) {
    return { expired: true, time: '0:00' }
  }

  const totalSeconds = Math.ceil((expiresAt - nowMs) / 1000)
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = totalSeconds % 60
  return {
    expired: false,
    time: `${minutes}:${seconds.toString().padStart(2, '0')}`,
  }
}
