const bakuTimeZone = 'Asia/Baku'

/** A calendar date in Asia/Baku, the timezone the posting forms use for "today". */
export function futureBakuDate(daysAhead: number): string {
  const today = new Intl.DateTimeFormat('en-CA', {
    timeZone: bakuTimeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(new Date())
  const [year, month, day] = today.split('-').map((part) => Number(part))
  const date = new Date(Date.UTC(year, month - 1, day))
  date.setUTCDate(date.getUTCDate() + daysAhead)
  const nextYear = date.getUTCFullYear()
  const nextMonth = String(date.getUTCMonth() + 1).padStart(2, '0')
  const nextDay = String(date.getUTCDate()).padStart(2, '0')
  return `${nextYear}-${nextMonth}-${nextDay}`
}
