import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { apiConfig } from '../api/client.ts'
import i18n from '../i18n/index.ts'
import { useAuthStore } from '../stores/authStore.ts'
import { renderApp } from '../test/renderApp.tsx'
import { installTelegramMock, uninstallTelegramMock } from '../test/telegramMock.ts'

const tokens = {
  accessToken: 'telegram-access',
  refreshToken: 'telegram-refresh',
  expiresAt: '2026-06-15T12:15:00.000Z',
  refreshTokenExpiresAt: '2026-07-15T12:00:00.000Z',
  userId: 'user-telegram',
  phoneLast4: '4567',
}

const originalBaseUrl = apiConfig.baseUrl

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  })
}

function problem(status: number, code: string) {
  return jsonResponse(status, {
    type: code,
    title: code,
    status,
    errors: [{ code, message: code }],
  })
}

describe('Telegram session bridge', () => {
  beforeEach(async () => {
    localStorage.setItem('sendify.locale', 'en')
    await i18n.changeLanguage('en')
    apiConfig.baseUrl = () => 'http://api.test'
    useAuthStore.setState({
      status: 'unknown',
      session: null,
      pendingOtp: null,
      telegramLinkPending: false,
      telegramBridgeError: null,
    })
    uninstallTelegramMock()
  })

  afterEach(() => {
    uninstallTelegramMock()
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

  it('signs in a linked Telegram user without showing the phone form', async () => {
    installTelegramMock({ initData: 'query_id=linked&hash=abc' })
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo | URL) => {
        const url = String(input)
        if (url.endsWith('/api/v1/auth/refresh')) {
          return problem(401, 'refresh_token.invalid')
        }
        if (url.endsWith('/api/v1/auth/telegram')) {
          return jsonResponse(200, { linked: true, ...tokens })
        }
        return problem(404, 'unexpected.error')
      }),
    )

    renderApp('/')

    expect(await screen.findByRole('link', { name: 'Go to the dashboard' })).toBeInTheDocument()
    expect(useAuthStore.getState().status).toBe('authenticated')
    expect(useAuthStore.getState().session?.phoneLast4).toBe('4567')
    expect(JSON.stringify(useAuthStore.getState())).not.toContain('telegram-refresh')
  })

  it('guides an unlinked Telegram user into phone OTP and sends initData on verify', async () => {
    const user = userEvent.setup()
    installTelegramMock({ initData: 'query_id=unlinked&hash=abc' })
    const fetchMock = vi.fn(async (input: RequestInfo | URL, _init?: RequestInit) => {
      const url = String(input)
      if (url.endsWith('/api/v1/auth/refresh')) {
        return problem(401, 'refresh_token.invalid')
      }
      if (url.endsWith('/api/v1/auth/telegram')) {
        return jsonResponse(200, {
          linked: false,
          accessToken: null,
          refreshToken: null,
          expiresAt: null,
          refreshTokenExpiresAt: null,
          userId: null,
          phoneLast4: null,
        })
      }
      if (url.endsWith('/api/v1/auth/otp/send')) {
        return jsonResponse(200, { expiresAt: new Date(Date.now() + 5 * 60 * 1000).toISOString() })
      }
      if (url.endsWith('/api/v1/auth/otp/verify')) {
        return jsonResponse(200, tokens)
      }
      return problem(404, 'unexpected.error')
    })
    vi.stubGlobal('fetch', fetchMock)

    renderApp('/')

    expect(await screen.findByRole('heading', { name: 'Enter your phone number' })).toBeInTheDocument()
    expect(screen.getByText('Sign in with your phone number to connect this Telegram account.')).toBeInTheDocument()

    await user.selectOptions(screen.getByLabelText('Country code'), 'PL')
    await user.type(screen.getByLabelText('Phone number'), '512345678')
    await user.click(screen.getByRole('button', { name: 'Send code' }))

    expect(await screen.findByRole('heading', { name: 'Enter the code' })).toBeInTheDocument()
    await user.type(screen.getByLabelText('Verification code'), '123456')
    await user.click(screen.getByRole('button', { name: 'Verify' }))

    expect(await screen.findByRole('heading', { name: 'Dashboard' })).toBeInTheDocument()
    const verifyCall = fetchMock.mock.calls.find((call) => String(call[0]).endsWith('/api/v1/auth/otp/verify'))
    expect(verifyCall).toBeTruthy()
    expect(JSON.parse(String(verifyCall?.[1]?.body))).toEqual({
      phoneNumber: '+48512345678',
      code: '123456',
      initData: 'query_id=unlinked&hash=abc',
    })
  })

  it('shows an error and keeps phone sign-in when initData is rejected', async () => {
    installTelegramMock({ initData: 'query_id=bad&hash=abc' })
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo | URL) => {
        const url = String(input)
        if (url.endsWith('/api/v1/auth/refresh')) {
          return problem(401, 'refresh_token.invalid')
        }
        if (url.endsWith('/api/v1/auth/telegram')) {
          return problem(401, 'telegram.init_data_invalid')
        }
        return problem(404, 'unexpected.error')
      }),
    )

    renderApp('/')

    expect(await screen.findByRole('heading', { name: 'Enter your phone number' })).toBeInTheDocument()
    expect(
      screen.getByRole('alert'),
    ).toHaveTextContent('Telegram sign-in data could not be verified. Open Sendify from Telegram again.')
    expect(useAuthStore.getState().telegramLinkPending).toBe(false)
  })

  it('does not call the Telegram endpoint in a standalone browser', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input)
      if (url.endsWith('/api/v1/auth/refresh')) {
        return problem(401, 'refresh_token.invalid')
      }
      return problem(500, 'unexpected.error')
    })
    vi.stubGlobal('fetch', fetchMock)

    renderApp('/login')

    expect(await screen.findByRole('heading', { name: 'Enter your phone number' })).toBeInTheDocument()
    expect(screen.queryByText('Sign in with your phone number to connect this Telegram account.')).not.toBeInTheDocument()
    expect(fetchMock.mock.calls.some((call) => String(call[0]).includes('/api/v1/auth/telegram'))).toBe(false)
  })
})
