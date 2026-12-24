export type CanonicalCity = {
  canonical: string
  aliases: readonly string[]
}

/** Canonical cities and aliases from CityAliasSeed. There is no cities API yet. */
export const canonicalCities: readonly CanonicalCity[] = [
  { canonical: 'Bakı', aliases: ['Baku', 'Баку'] },
  { canonical: 'Gəncə', aliases: ['Ganja', 'Gence'] },
  { canonical: 'Sumqayıt', aliases: ['Sumgait'] },
  { canonical: 'Lənkəran', aliases: ['Lankaran'] },
  { canonical: 'Naxçıvan', aliases: ['Nakhchivan'] },
]

export type CitySuggestion = {
  canonical: string
  matchedAlias: string | null
}

export function citySearchKey(value: string): string {
  return value
    .trim()
    .normalize('NFD')
    .replace(/\p{M}/gu, '')
    .replaceAll('ı', 'i')
    .replaceAll('İ', 'i')
    .replaceAll('ə', 'e')
    .replaceAll('Ə', 'e')
    .toLocaleLowerCase('en-US')
}

export function suggestCities(query: string): CitySuggestion[] {
  const key = citySearchKey(query)
  if (key.length === 0) {
    return canonicalCities.map((city) => ({ canonical: city.canonical, matchedAlias: null }))
  }

  const matches: CitySuggestion[] = []
  for (const city of canonicalCities) {
    const names = [city.canonical, ...city.aliases]
    const hit = names.find((name) => citySearchKey(name).includes(key))
    if (!hit) {
      continue
    }

    matches.push({
      canonical: city.canonical,
      matchedAlias: hit === city.canonical ? null : hit,
    })
  }

  return matches
}

export function resolveCanonicalCity(value: string): string | null {
  const key = citySearchKey(value)
  if (key.length === 0) {
    return null
  }

  for (const city of canonicalCities) {
    if (citySearchKey(city.canonical) === key) {
      return city.canonical
    }

    if (city.aliases.some((alias) => citySearchKey(alias) === key)) {
      return city.canonical
    }
  }

  return null
}
