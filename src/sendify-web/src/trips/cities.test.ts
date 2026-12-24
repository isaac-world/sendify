import { describe, expect, it } from 'vitest'

import { resolveCanonicalCity, suggestCities } from './cities.ts'

describe('city alias suggestions', () => {
  it('matches Baku to Bakı', () => {
    expect(suggestCities('Baku')).toEqual([{ canonical: 'Bakı', matchedAlias: 'Baku' }])
    expect(resolveCanonicalCity('Baku')).toBe('Bakı')
  })

  it('matches Ganja and Gence to Gəncə', () => {
    expect(suggestCities('Ganja')[0]?.canonical).toBe('Gəncə')
    expect(suggestCities('Gence')[0]?.canonical).toBe('Gəncə')
  })

  it('matches Cyrillic Баку to Bakı', () => {
    expect(suggestCities('Баку')).toEqual([{ canonical: 'Bakı', matchedAlias: 'Баку' }])
  })

  it('lists every canonical city when the query is empty', () => {
    expect(suggestCities('').map((item) => item.canonical)).toEqual([
      'Bakı',
      'Gəncə',
      'Sumqayıt',
      'Lənkəran',
      'Naxçıvan',
    ])
  })
})
