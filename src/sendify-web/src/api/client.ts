import { problemFromResponse, ApiRequestError } from './errors.ts'
import { sessionBridge } from './sessionBridge.ts'
import type { TokenResponse } from './types.ts'

const refreshPath = '/api/v1/auth/refresh'

export type RequestOptions = {
  method?: 'GET' | 'POST' | 'PUT'
  body?: unknown
  anonymous?: boolean
  retryOnUnauthorized?: boolean
}

export const apiConfig = {
  baseUrl(): string | undefined {
    return import.meta.env.VITE_API_BASE_URL
  },
}

export function apiBaseUrl(): string {
  const configured = apiConfig.baseUrl()
  if (typeof configured !== 'string') {
    return ''
  }

  return configured.trim().replace(/\/$/, '')
}

let refreshInFlight: Promise<TokenResponse> | null = null

export function refreshSession(): Promise<TokenResponse> {
  if (!refreshInFlight) {
    refreshInFlight = performRefresh().finally(() => {
      refreshInFlight = null
    })
  }

  return refreshInFlight
}

async function performRefresh(): Promise<TokenResponse> {
  const refreshToken = sessionBridge().getRefreshToken()
  if (!refreshToken) {
    sessionBridge().clearSession()
    throw new ApiRequestError(401, 'refresh_token.required', [
      { code: 'refresh_token.required', message: '' },
    ])
  }

  try {
    const tokens = await apiRequest<TokenResponse>(refreshPath, {
      method: 'POST',
      body: { refreshToken },
      anonymous: true,
      retryOnUnauthorized: false,
    })
    sessionBridge().applyTokens(tokens)
    return tokens
  } catch (error) {
    sessionBridge().clearSession()
    throw error
  }
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers = new Headers()
  headers.set('Accept', 'application/json, application/problem+json')
  if (options.body !== undefined) {
    headers.set('Content-Type', 'application/json')
  }

  if (!options.anonymous) {
    const accessToken = sessionBridge().getAccessToken()
    if (accessToken) {
      headers.set('Authorization', `Bearer ${accessToken}`)
    }
  }

  let response: Response
  try {
    response = await fetch(`${apiBaseUrl()}${path}`, {
      method: options.method ?? 'GET',
      headers,
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
    })
  } catch {
    throw new ApiRequestError(0, 'network', [{ code: 'network', message: '' }])
  }

  if (response.status === 204 || response.status === 205) {
    return undefined as T
  }

  const raw = await response.text()
  let payload: unknown = null
  if (raw.length > 0) {
    try {
      payload = JSON.parse(raw) as unknown
    } catch {
      throw new ApiRequestError(response.status, 'unexpected.error', [
        { code: 'unexpected.error', message: '' },
      ])
    }
  }

  if (!response.ok) {
    const problem = problemFromResponse(response.status, payload)
    const shouldRefresh =
      response.status === 401 &&
      !options.anonymous &&
      options.retryOnUnauthorized !== false &&
      path !== refreshPath

    if (shouldRefresh) {
      const refreshed = await refreshSession().then(
        () => true,
        () => false,
      )
      if (refreshed) {
        return apiRequest<T>(path, { ...options, retryOnUnauthorized: false })
      }
    }

    throw problem
  }

  return payload as T
}
