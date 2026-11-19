import type { TokenResponse } from './types.ts'

export type SessionBridge = {
  getAccessToken: () => string | null
  getRefreshToken: () => string | null
  applyTokens: (tokens: TokenResponse) => void
  clearSession: () => void
}

let current: SessionBridge | null = null

export function registerSessionBridge(bridge: SessionBridge): void {
  current = bridge
}

export function sessionBridge(): SessionBridge {
  if (!current) {
    throw new Error('Auth session bridge is not registered.')
  }

  return current
}
