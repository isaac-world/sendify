import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { apiConfig, refreshSession } from './client.ts'
import {
  changeTripStatus,
  closeSendRequest,
  createContactEvent,
  getSendRequest,
  getTrip,
  listMySendRequests,
  listMyTrips,
  listSendRequestMatches,
  listTripMatches,
  logout,
  postSendRequest,
  postTrip,
  sendRegistrationOtp,
  verifyRegistrationOtp,
} from './endpoints.ts'
import { registerSessionBridge } from './sessionBridge.ts'
import type { PostSendRequestBody, PostTripBody, TokenResponse } from './types.ts'

const tokens: TokenResponse = {
  accessToken: 'access-token',
  refreshToken: 'refresh-token',
  expiresAt: '2026-06-15T12:15:00.000Z',
  refreshTokenExpiresAt: '2026-07-15T12:00:00.000Z',
  userId: 'user-1',
  phoneLast4: '4567',
}

const tripBody: PostTripBody = {
  fromCity: 'Bakı',
  fromCountry: 'AZ',
  toCity: 'Gəncə',
  toCountry: 'AZ',
  travelDate: '2026-12-15',
  acceptedParcelTypes: ['Documents'],
  maxWeightKg: 5,
  priceAmount: 20,
  priceCurrency: 'AZN',
  priceNegotiable: false,
  contactChannels: ['WhatsApp'],
  notes: null,
  email: null,
}

const sendRequestBody: PostSendRequestBody = {
  fromCity: 'Bakı',
  fromCountry: 'AZ',
  toCity: 'Gəncə',
  toCountry: 'AZ',
  deadline: '2026-12-20',
  parcelType: 'Documents',
  weightKg: 2,
  lengthCm: null,
  widthCm: null,
  heightCm: null,
  notes: null,
}

let accessToken: string | null
const originalBaseUrl = apiConfig.baseUrl

function jsonResponse(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

function lastRequest(): { url: string; init: RequestInit } {
  const call = vi.mocked(fetch).mock.calls.at(-1)
  if (!call) {
    throw new Error('fetch was not called')
  }

  return { url: String(call[0]), init: (call[1] ?? {}) as RequestInit }
}

describe('api client', () => {
  beforeEach(() => {
    accessToken = 'access-token'
    registerSessionBridge({
      getAccessToken: () => accessToken,
      applyTokens: (next) => {
        accessToken = next.accessToken
      },
      clearSession: () => {
        accessToken = null
      },
    })
    apiConfig.baseUrl = () => 'http://api.test'
    vi.stubGlobal('fetch', vi.fn())
  })

  afterEach(() => {
    apiConfig.baseUrl = originalBaseUrl
    vi.unstubAllGlobals()
  })

  it('joins the configured base URL without a double slash', async () => {
    apiConfig.baseUrl = () => 'http://api.test/'
    vi.mocked(fetch).mockResolvedValue(jsonResponse(200, { expiresAt: '2026-06-15T12:05:00.000Z' }))

    await sendRegistrationOtp('+994501234567')

    expect(lastRequest().url).toBe('http://api.test/api/v1/auth/otp/send')
    expect(lastRequest().init.method).toBe('POST')
    expect(JSON.parse(String(lastRequest().init.body))).toEqual({ phoneNumber: '+994501234567' })
    expect(new Headers(lastRequest().init.headers).get('Authorization')).toBeNull()
  })

  it('uses a same-origin path when the base URL is empty', async () => {
    apiConfig.baseUrl = () => ''
    vi.mocked(fetch).mockResolvedValue(jsonResponse(200, { expiresAt: '2026-06-15T12:05:00.000Z' }))

    await sendRegistrationOtp('+994501234567')

    expect(lastRequest().url).toBe('/api/v1/auth/otp/send')
  })

  it('calls each /api/v1 route with the contract path', async () => {
    vi.mocked(fetch).mockImplementation(async (url, init) => {
      if (String(url).endsWith('/api/v1/auth/logout')) {
        return new Response(null, { status: 204 })
      }

      if (String(url).endsWith('/api/v1/auth/refresh')) {
        return jsonResponse(200, tokens)
      }

      return jsonResponse(200, { ok: true, method: init?.method ?? 'GET', url: String(url) })
    })

    const id = '11111111-1111-7111-8111-111111111111'
    await sendRegistrationOtp('+994501234567')
    await verifyRegistrationOtp('+994501234567', '123456')
    await refreshSession()
    await logout()
    await postTrip(tripBody)
    await listMyTrips()
    await getTrip(id)
    await changeTripStatus(id, 'Occupied')
    await listTripMatches(id)
    await postSendRequest(sendRequestBody)
    await listMySendRequests()
    await getSendRequest(id)
    await closeSendRequest(id)
    await listSendRequestMatches(id)
    await createContactEvent({ tripId: id, sendRequestId: id, channel: 'WhatsApp' })

    const calls = vi.mocked(fetch).mock.calls.map(([url, init]) => ({
      url: String(url),
      method: (init as RequestInit | undefined)?.method ?? 'GET',
      body: (init as RequestInit | undefined)?.body,
    }))

    expect(calls.map((call) => `${call.method} ${call.url}`)).toEqual([
      'POST http://api.test/api/v1/auth/otp/send',
      'POST http://api.test/api/v1/auth/otp/verify',
      'POST http://api.test/api/v1/auth/refresh',
      'POST http://api.test/api/v1/auth/logout',
      'POST http://api.test/api/v1/trips',
      'GET http://api.test/api/v1/trips',
      `GET http://api.test/api/v1/trips/${id}`,
      `PUT http://api.test/api/v1/trips/${id}/status`,
      `GET http://api.test/api/v1/trips/${id}/matches`,
      'POST http://api.test/api/v1/send-requests',
      'GET http://api.test/api/v1/send-requests',
      `GET http://api.test/api/v1/send-requests/${id}`,
      `PUT http://api.test/api/v1/send-requests/${id}/status`,
      `GET http://api.test/api/v1/send-requests/${id}/matches`,
      'POST http://api.test/api/v1/contact-events',
    ])
    expect(JSON.parse(String(calls[7]?.body))).toEqual({ status: 'Occupied' })
    expect(JSON.parse(String(calls[12]?.body))).toEqual({ status: 'Closed' })
    expect(JSON.parse(String(calls[2]?.body))).toEqual({})
    expect(calls[1] && (vi.mocked(fetch).mock.calls[1]?.[1] as RequestInit | undefined)?.credentials).toBe('include')
    expect((vi.mocked(fetch).mock.calls[2]?.[1] as RequestInit | undefined)?.credentials).toBe('include')
    expect((vi.mocked(fetch).mock.calls[3]?.[1] as RequestInit | undefined)?.credentials).toBe('include')
  })

  it('maps a problem response onto the backend error code', async () => {
    vi.mocked(fetch).mockResolvedValue(
      jsonResponse(503, {
        type: 'otp.delivery_unavailable',
        title: 'The code could not be sent.',
        status: 503,
        errors: [{ code: 'otp.delivery_unavailable', message: 'The code could not be sent.' }],
      }),
    )

    await expect(sendRegistrationOtp('+994501234567')).rejects.toMatchObject({
      status: 503,
      code: 'otp.delivery_unavailable',
    })
  })

  it('does not refresh the session for an anonymous OTP failure', async () => {
    vi.mocked(fetch).mockResolvedValue(
      jsonResponse(401, {
        type: 'otp.incorrect',
        title: 'The code is incorrect.',
        status: 401,
        errors: [{ code: 'otp.incorrect', message: 'The code is incorrect.' }],
      }),
    )

    await expect(verifyRegistrationOtp('+994501234567', '000000')).rejects.toMatchObject({
      status: 401,
      code: 'otp.incorrect',
    })
    expect(fetch).toHaveBeenCalledTimes(1)
    expect(accessToken).toBe('access-token')
  })

  it('refreshes once and retries an expired access token', async () => {
    let refreshCalls = 0
    vi.mocked(fetch).mockImplementation(async (url, init) => {
      const href = String(url)
      const authorization = new Headers(init?.headers).get('Authorization')
      if (href.endsWith('/api/v1/auth/refresh')) {
        refreshCalls += 1
        return jsonResponse(200, { ...tokens, accessToken: 'new-access', refreshToken: 'new-refresh' })
      }

      if (authorization === 'Bearer new-access') {
        return jsonResponse(200, { id: 'trip-1' })
      }

      return jsonResponse(401, {
        type: 'auth.required',
        title: 'Sign in to continue.',
        status: 401,
        errors: [{ code: 'auth.required', message: 'Sign in to continue.' }],
      })
    })

    const [first, second] = await Promise.all([getTrip('trip-1'), getTrip('trip-1')])

    expect(first).toEqual({ id: 'trip-1' })
    expect(second).toEqual({ id: 'trip-1' })
    expect(refreshCalls).toBe(1)
    expect(accessToken).toBe('new-access')
    expect(JSON.stringify(localStorage)).not.toContain('new-refresh')
    expect(JSON.stringify(sessionStorage)).not.toContain('new-refresh')
  })

  it('clears the session when refresh is rejected', async () => {
    vi.mocked(fetch).mockResolvedValue(
      jsonResponse(401, {
        type: 'refresh_token.invalid',
        title: 'The session is not valid.',
        status: 401,
        errors: [{ code: 'refresh_token.invalid', message: 'The session is not valid.' }],
      }),
    )

    await expect(refreshSession()).rejects.toMatchObject({ code: 'refresh_token.invalid' })
    expect(accessToken).toBeNull()
  })

  it('maps a network failure', async () => {
    vi.mocked(fetch).mockRejectedValue(new TypeError('offline'))

    await expect(sendRegistrationOtp('+994501234567')).rejects.toMatchObject({ status: 0, code: 'network' })
  })
})
