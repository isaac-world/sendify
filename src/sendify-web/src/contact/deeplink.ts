const allowedSchemes = new Set(['https:', 'tel:', 'sms:', 'mailto:', 'tg:'])

export function isAllowedContactDeeplink(value: string): boolean {
  try {
    const url = new URL(value)
    return allowedSchemes.has(url.protocol)
  } catch {
    return false
  }
}

export function openContactDeeplink(value: string): boolean {
  if (!isAllowedContactDeeplink(value)) {
    return false
  }

  const opened = window.open(value, '_blank', 'noopener,noreferrer')
  if (!opened) {
    window.location.assign(value)
  }
  return true
}
