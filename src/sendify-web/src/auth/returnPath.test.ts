import { describe, expect, it } from 'vitest'

import { safeReturnPath } from './returnPath.ts'

describe('safeReturnPath', () => {
  it('returns the in-app path that sent the person to sign in', () => {
    expect(safeReturnPath({ from: '/traveler' })).toBe('/traveler')
  })

  it.each([null, {}, { from: 'https://example.com' }, { from: '//example.com' }, { from: '/login' }, { from: '/login/verify' }])(
    'falls back to the dashboard for %j',
    (state) => {
      expect(safeReturnPath(state)).toBe('/dashboard')
    },
  )
})
