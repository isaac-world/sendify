import { afterEach, describe, expect, it, vi } from 'vitest'

import { apiConfig } from '../api/client.ts'
import type { TokenResponse } from '../api/types.ts'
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

function storageDump(): string {
  return `${JSON.stringify(localStorage)} ${JSON.stringify(sessionStorage)} ${document.cookie}`
}

describe('auth store', () => {
  afterEach(() => {
    sessionStorage.clear()
    localStorage.clear()
    apiConfig.baseUrl = originalBaseUrl
    vi.unstubAllGlobals()
    useAuthStore.setState({
      status: 'anonymous',
      session: null,
      pendingOtp: null,
      telegramLinkPending: false,
      telegramBridgeError: null,
    })
  })

  it('keeps the access token in memory and does not persist the refresh token', () => {
    useAuthStore.getState().applyTokens(tokens)

    expect(useAuthStore.getState().session).toEqual({
      accessToken: 'access-token',
      accessTokenExpiresAt: '2026-06-15T12:15:00.000Z',
      userId: 'user-1',
      phoneLast4: '4567',
    })
    expect(useAuthStore.getState().session).not.toHaveProperty('refreshToken')
    expect(JSON.stringify(useAuthStore.getState())).not.toContain('refresh-token')
    expect(storageDump()).not.toContain('refresh-token')
    expect(storageDump()).not.toContain('access-token')
    expect(useAuthStore.getState().status).toBe('authenticated')
  })

  it('drops the in-memory session on sign-out', () => {
    useAuthStore.getState().applyTokens(tokens)
    useAuthStore.getState().clearLocalSession()

    expect(useAuthStore.getState().session).toBeNull()
    expect(useAuthStore.getState().status).toBe('anonymous')
    expect(storageDump()).not.toContain('refresh-token')
  })

  it('restores a session from the refresh cookie without sending a refresh token body', async () => {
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

    useAuthStore.setState({ status: 'unknown', session: null, pendingOtp: null })
    await expect(useAuthStore.getState().hydrate()).resolves.toBe(true)

    expect(useAuthStore.getState().session).toMatchObject({
      accessToken: 'restored-access',
      phoneLast4: '4567',
    })
    expect(useAuthStore.getState().session).not.toHaveProperty('refreshToken')
    const init = vi.mocked(fetch).mock.calls[0]?.[1] as RequestInit | undefined
    expect(init?.credentials).toBe('include')
    expect(JSON.parse(String(init?.body))).toEqual({})
    expect(storageDump()).not.toContain('rotated-refresh')
    expect(storageDump()).not.toContain('restored-access')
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
    expect(JSON.stringify(sessionStorage)).not.toContain('+994501234567')
    expect(JSON.stringify(localStorage)).not.toContain('+994501234567')
  })
})
