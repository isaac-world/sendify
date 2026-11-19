import type { ApiErrorBody } from './types.ts'

export class ApiRequestError extends Error {
  readonly status: number
  readonly code: string
  readonly errors: readonly ApiErrorBody[]

  constructor(status: number, code: string, errors: readonly ApiErrorBody[]) {
    super(code)
    this.name = 'ApiRequestError'
    this.status = status
    this.code = code
    this.errors = errors
  }
}

export function isApiRequestError(error: unknown): error is ApiRequestError {
  return error instanceof ApiRequestError
}

export function messageKeyForCode(code: string): string {
  if (code === 'network') {
    return 'errors.network'
  }

  return `errors.${code}`
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

export function problemFromResponse(status: number, payload: unknown): ApiRequestError {
  if (isRecord(payload) && Array.isArray(payload.errors)) {
    const errors = payload.errors.flatMap((item) => {
      if (!isRecord(item) || typeof item.code !== 'string' || item.code.length === 0) {
        return []
      }

      return [
        {
          code: item.code,
          message: typeof item.message === 'string' ? item.message : '',
        },
      ]
    })

    if (errors.length > 0 && errors[0]) {
      return new ApiRequestError(status, errors[0].code, errors)
    }
  }

  if (isRecord(payload) && typeof payload.type === 'string' && payload.type.length > 0) {
    const message = typeof payload.title === 'string' ? payload.title : ''
    return new ApiRequestError(status, payload.type, [{ code: payload.type, message }])
  }

  return new ApiRequestError(status, 'unexpected.error', [{ code: 'unexpected.error', message: '' }])
}
