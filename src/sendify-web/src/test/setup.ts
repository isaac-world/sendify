import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach, beforeEach, vi } from 'vitest'

localStorage.setItem('sendify.locale', 'en')
localStorage.removeItem('sendify.theme')

beforeEach(() => {
  vi.stubGlobal(
    'fetch',
    vi.fn().mockResolvedValue(
      new Response(
        JSON.stringify({
          type: 'refresh_token.required',
          title: 'A refresh token is required.',
          status: 400,
          errors: [{ code: 'refresh_token.required', message: 'A refresh token is required.' }],
        }),
        { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
      ),
    ),
  )
})

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})
