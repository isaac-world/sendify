import { useQuery } from '@tanstack/react-query'

import { supportedLocales } from './i18n/supportedLocales.ts'

export const localeChoices = supportedLocales.map((code) => ({
  code,
  labelKey: `locale.${code}`,
}))

export function useSupportedLocales() {
  return useQuery({
    queryKey: ['supported-locales'],
    queryFn: () => localeChoices,
    staleTime: Infinity,
  })
}
