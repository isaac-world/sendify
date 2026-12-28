const bakuTimeZone = 'Asia/Baku'

export function todayInBaku(now = new Date()): string {
  return new Intl.DateTimeFormat('en-CA', {
    timeZone: bakuTimeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(now)
}

export function formatTravelDate(isoDate: string, locale: string): string {
  const [year, month, day] = isoDate.split('-').map((part) => Number(part))
  if (!year || !month || !day) {
    return isoDate
  }

  return new Intl.DateTimeFormat(locale, {
    dateStyle: 'medium',
    timeZone: 'UTC',
  }).format(new Date(Date.UTC(year, month - 1, day)))
}

export function isTripExpired(expiresAt: string, now = new Date()): boolean {
  const expiry = Date.parse(expiresAt)
  if (Number.isNaN(expiry)) {
    return false
  }

  return expiry <= now.getTime()
}

export function formatMoney(amount: number, currency: string, locale: string): string {
  try {
    return new Intl.NumberFormat(locale, { style: 'currency', currency }).format(amount)
  } catch {
    return `${amount} ${currency}`
  }
}
