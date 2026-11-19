// The API returns the refresh token in the JSON body. This browser tab keeps it
// in sessionStorage so a reload can call POST /api/v1/auth/refresh. The access
// token stays in memory. An httpOnly cookie would need Set-Cookie on the API.
const storageKey = 'sendify.refreshSession'

export type PersistedRefresh = {
  refreshToken: string
  refreshTokenExpiresAt: string
  userId: string
  phoneLast4: string
}

function storage(): Storage | null {
  try {
    return globalThis.sessionStorage
  } catch {
    return null
  }
}

export function readPersistedRefresh(): PersistedRefresh | null {
  const current = storage()
  if (!current) {
    return null
  }

  const raw = current.getItem(storageKey)
  if (!raw) {
    return null
  }

  try {
    const parsed = JSON.parse(raw) as Partial<PersistedRefresh>
    if (
      typeof parsed.refreshToken !== 'string' ||
      parsed.refreshToken.length === 0 ||
      typeof parsed.refreshTokenExpiresAt !== 'string' ||
      typeof parsed.userId !== 'string' ||
      typeof parsed.phoneLast4 !== 'string'
    ) {
      return null
    }

    return {
      refreshToken: parsed.refreshToken,
      refreshTokenExpiresAt: parsed.refreshTokenExpiresAt,
      userId: parsed.userId,
      phoneLast4: parsed.phoneLast4,
    }
  } catch {
    return null
  }
}

export function writePersistedRefresh(session: PersistedRefresh): void {
  storage()?.setItem(storageKey, JSON.stringify(session))
}

export function clearPersistedRefresh(): void {
  storage()?.removeItem(storageKey)
}
