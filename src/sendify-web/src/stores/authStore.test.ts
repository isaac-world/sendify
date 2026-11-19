import { afterEach, describe, expect, it, vi } from 'vitest'

import { apiConfig } from '../api/client.ts'
import type { TokenResponse } from '../api/types.ts'
import { readPersistedRefresh } from '../auth/persistedRefresh.ts'
import { useAuthStore } from './authStore.ts'

const tokens: TokenResponse = {
  accessToken: 'access-token',
  refreshToken: 'refresh-token',
  expiresAt: '2026-06-15T12:15:00.000Z',
  refreshTokenExpiresAt: '2026-07-15T12:00:00.000Z',
  userId: 'user-1',
  phoneLast4: '4567',
}

const originalBaseUrl = apiConfig.baseUrl

describe('auth store', () => {
  afterEach(() => {
    sessionStorage.clear()
    apiConfig.baseUrl = originalBaseUrl
    vi.unstubAllGlobals()
    useAuthStore.setState({ status: 'anonymous', session: null, pendingOtp: null })
  })

  it('keeps the access token in memory and the refresh token in session storage', () => {
    useAuthStore.getState().applyTokens(tokens)

    const raw = sessionStorage.getItem('sendify.refreshSession')
    expect(raw).toBeTruthy()
    expect(raw).not.toContain('access-token')
    expect(readPersistedRefresh()).toEqual({
      refreshToken: 'refresh-token',
      refreshTokenExpiresAt: '2026-07-15T12:00:00.000Z',
      userId: 'user-1',
      phoneLast4: '4567',
    })
    expect(useAuthStore.getState().session?.accessToken).toBe('access-token')
    expect(useAuthStore.getState().status).toBe('authenticated')
  })

  it('drops the saved refresh token on sign-out', () => {
    useAuthStore.getState().applyTokens(tokens)
    useAuthStore.getState().clearLocalSession()

    expect(sessionStorage.getItem('sendify.refreshSession')).toBeNull()
    expect(useAuthStore.getState().session).toBeNull()
    expect(useAuthStore.getState().status).toBe('anonymous')
  })

  it('restores a session from the saved refresh token', async () => {
    sessionStorage.setItem(
      'sendify.refreshSession',
      JSON.stringify({
        refreshToken: 'stored-refresh',
        refreshTokenExpiresAt: '2026-07-15T12:00:00.000Z',
        userId: 'user-1',
        phoneLast4: '4567',
      }),
    )
    apiConfig.baseUrl = () => 'http://api.test'
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        new Response(JSON.stringify({ ...tokens, accessToken: 'restored-access', refreshToken: 'rotated-refresh' }), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        }),
      ),
    )

    await expect(useAuthStore.getState().hydrate()).resolves.toBe(true)

    expect(useAuthStore.getState().session).toMatchObject({
      accessToken: 'restored-access',
      refreshToken: 'rotated-refresh',
      phoneLast4: '4567',
    })
    const init = vi.mocked(fetch).mock.calls[0]?.[1] as RequestInit | undefined
    expect(JSON.parse(String(init?.body))).toEqual({ refreshToken: 'stored-refresh' })
    expect(sessionStorage.getItem('sendify.refreshSession')).not.toContain('access-token')
    expect(sessionStorage.getItem('sendify.refreshSession')).toContain('rotated-refresh')
  })

  it('counts OTP sends without putting the full number into storage', () => {
    useAuthStore.getState().startPending({
      phoneE164: '+994501234567',
      phoneLast4: '4567',
      expiresAt: '2026-06-15T12:05:00.000Z',
      sendsUsed: 1,
    })
    useAuthStore.getState().noteResend('2026-06-15T12:06:00.000Z')

    expect(useAuthStore.getState().pendingOtp).toMatchObject({ phoneLast4: '4567', sendsUsed: 2 })
    expect(sessionStorage.getItem('sendify.refreshSession')).toBeNull()
    expect(JSON.stringify(sessionStorage)).not.toContain('+994501234567')
  })
})
