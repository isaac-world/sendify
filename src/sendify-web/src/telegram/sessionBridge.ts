import { signInWithTelegram } from '../api/endpoints.ts'
import { isApiRequestError } from '../api/errors.ts'
import type { TokenResponse } from '../api/types.ts'
import { getTelegramMiniApp } from './webApp.ts'

export type TelegramBridgeResult =
  | { status: 'skipped' }
  | { status: 'linked'; tokens: TokenResponse }
  | { status: 'unlinked' }
  | { status: 'error'; code: string }

export function readTelegramInitData(): string | null {
  const webApp = getTelegramMiniApp()
  if (!webApp || typeof webApp.initData !== 'string') {
    return null
  }

  const initData = webApp.initData.trim()
  return initData.length > 0 ? initData : null
}

export function telegramInitDataForLink(linkPending: boolean): string | undefined {
  if (!linkPending) {
    return undefined
  }

  return readTelegramInitData() ?? undefined
}

function tokensFromTelegram(response: {
  accessToken: string | null
  refreshToken: string | null
  expiresAt: string | null
  refreshTokenExpiresAt: string | null
  userId: string | null
  phoneLast4: string | null
}): TokenResponse | null {
  if (
    !response.accessToken ||
    !response.refreshToken ||
    !response.expiresAt ||
    !response.refreshTokenExpiresAt ||
    !response.userId ||
    !response.phoneLast4
  ) {
    return null
  }

  return {
    accessToken: response.accessToken,
    refreshToken: response.refreshToken,
    expiresAt: response.expiresAt,
    refreshTokenExpiresAt: response.refreshTokenExpiresAt,
    userId: response.userId,
    phoneLast4: response.phoneLast4,
  }
}

export async function attemptTelegramSessionBridge(): Promise<TelegramBridgeResult> {
  const initData = readTelegramInitData()
  if (!initData) {
    return { status: 'skipped' }
  }

  try {
    const response = await signInWithTelegram(initData)
    if (!response.linked) {
      return { status: 'unlinked' }
    }

    const tokens = tokensFromTelegram(response)
    if (!tokens) {
      return { status: 'error', code: 'unexpected.error' }
    }

    return { status: 'linked', tokens }
  } catch (error) {
    if (isApiRequestError(error)) {
      return { status: 'error', code: error.code }
    }

    return { status: 'error', code: 'unexpected.error' }
  }
}
