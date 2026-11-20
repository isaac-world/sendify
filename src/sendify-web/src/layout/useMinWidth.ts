import { useEffect, useState } from 'react'

function matchesQuery(query: string): boolean {
  if (typeof window === 'undefined' || typeof window.matchMedia !== 'function') {
    return true
  }

  try {
    return window.matchMedia(query).matches
  } catch {
    return true
  }
}

/** True when the viewport is at least `minWidthPx`. Missing matchMedia is treated as wide. */
export function useMinWidth(minWidthPx: number): boolean {
  const query = `(min-width: ${minWidthPx}px)`
  const [matches, setMatches] = useState(() => matchesQuery(query))

  useEffect(() => {
    if (typeof window.matchMedia !== 'function') {
      return undefined
    }

    let media: MediaQueryList
    try {
      media = window.matchMedia(query)
    } catch {
      return undefined
    }

    const onChange = () => {
      setMatches(media.matches)
    }
    onChange()
    media.addEventListener('change', onChange)
    return () => {
      media.removeEventListener('change', onChange)
    }
  }, [query])

  return matches
}
