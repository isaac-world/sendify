import { create } from 'zustand'

import { refreshSession } from '../api/client.ts'
import { registerSessionBridge } from '../api/sessionBridge.ts'
import { clearPersistedRefresh, readPersistedRefresh, writePersistedRefresh } from '../auth/persistedRefresh.ts'
import type { TokenResponse } from '../api/types.ts'

export type Session = {
  accessToken: string
  accessTokenExpiresAt: string
  refreshToken: string
  refreshTokenExpiresAt: string
  userId: string
  phoneLast4: string
}

export type PendingOtp = {
  phoneE164: string
  phoneLast4: string
  expiresAt: string
  sendsUsed: number
}

type AuthStatus = 'unknown' | 'anonymous' | 'authenticated'

type AuthState = {
  status: AuthStatus
  session: Session | null
  pendingOtp: PendingOtp | null
  hydrate: () => Promise<boolean>
  applyTokens: (tokens: TokenResponse) => void
  clearLocalSession: () => void
  startPending: (pending: PendingOtp) => void
  noteResend: (expiresAt: string) => void
  markRateLimited: (maxSends: number) => void
  clearPending: () => void
}

let hydrateInFlight: Promise<boolean> | null = null

function toSession(tokens: TokenResponse): Session {
  return {
    accessToken: tokens.accessToken,
    accessTokenExpiresAt: tokens.expiresAt,
    refreshToken: tokens.refreshToken,
    refreshTokenExpiresAt: tokens.refreshTokenExpiresAt,
    userId: tokens.userId,
    phoneLast4: tokens.phoneLast4,
  }
}

export const useAuthStore = create<AuthState>((set, get) => ({
  status: readPersistedRefresh() ? 'unknown' : 'anonymous',
  session: null,
  pendingOtp: null,
  hydrate: () => {
    if (!hydrateInFlight) {
      hydrateInFlight = restoreSession(set, get).finally(() => {
        hydrateInFlight = null
      })
    }

    return hydrateInFlight
  },
  applyTokens: (tokens) => {
    const session = toSession(tokens)
    writePersistedRefresh({
      refreshToken: session.refreshToken,
      refreshTokenExpiresAt: session.refreshTokenExpiresAt,
      userId: session.userId,
      phoneLast4: session.phoneLast4,
    })
    set({ session, status: 'authenticated' })
  },
  clearLocalSession: () => {
    clearPersistedRefresh()
    set({ session: null, status: 'anonymous', pendingOtp: null })
  },
  startPending: (pending) => {
    set({ pendingOtp: pending })
  },
  noteResend: (expiresAt) => {
    const pending = get().pendingOtp
    if (!pending) {
      return
    }

    set({ pendingOtp: { ...pending, expiresAt, sendsUsed: pending.sendsUsed + 1 } })
  },
  markRateLimited: (maxSends) => {
    const pending = get().pendingOtp
    if (!pending) {
      return
    }

    set({ pendingOtp: { ...pending, sendsUsed: maxSends } })
  },
  clearPending: () => {
    set({ pendingOtp: null })
  },
}))

async function restoreSession(
  set: (partial: Partial<AuthState>) => void,
  get: () => AuthState,
): Promise<boolean> {
  if (get().session?.accessToken) {
    set({ status: 'authenticated' })
    return true
  }

  if (!readPersistedRefresh()) {
    set({ status: 'anonymous' })
    return false
  }

  try {
    await refreshSession()
    return true
  } catch {
    set({ status: 'anonymous', session: null })
    return false
  }
}

registerSessionBridge({
  getAccessToken: () => useAuthStore.getState().session?.accessToken ?? null,
  getRefreshToken: () =>
    useAuthStore.getState().session?.refreshToken ?? readPersistedRefresh()?.refreshToken ?? null,
  applyTokens: (tokens) => {
    useAuthStore.getState().applyTokens(tokens)
  },
  clearSession: () => {
    useAuthStore.getState().clearLocalSession()
  },
})
