import { useQuery } from '@tanstack/react-query'

export const supportedLocales = [
  { code: 'az', labelKey: 'locale.az' },
  { code: 'en', labelKey: 'locale.en' },
  { code: 'ru', labelKey: 'locale.ru' },
] as const

export function useSupportedLocales() {
  return useQuery({
    queryKey: ['supported-locales'],
    queryFn: () => supportedLocales,
    staleTime: Infinity,
  })
}
