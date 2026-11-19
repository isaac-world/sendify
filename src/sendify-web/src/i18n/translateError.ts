import type { TFunction } from 'i18next'

import { isApiRequestError, messageKeyForCode } from '../api/errors.ts'

export function translateApiError(error: unknown, t: TFunction): string {
  if (!isApiRequestError(error) || error.errors.length === 0) {
    return t('errors.unexpected.error')
  }

  const seen = new Set<string>()
  const parts: string[] = []
  for (const item of error.errors) {
    const message = t(messageKeyForCode(item.code), { defaultValue: t('errors.unexpected.error') })
    if (!seen.has(message)) {
      seen.add(message)
      parts.push(message)
    }
  }

  return parts.join(' ')
}
