import { useTranslation } from 'react-i18next'

import { useSupportedLocales } from '../locales.ts'
import { useUiStore } from '../stores/uiStore.ts'
import { secondaryButtonClass } from '../ui/classes.ts'

export function LanguageSwitcher() {
  const { t } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const setLocale = useUiStore((state) => state.setLocale)
  const locales = useSupportedLocales()

  return (
    <div role="group" aria-label={t('locale.label')} className="flex flex-wrap gap-2">
      {locales.isPending ? <p>{t('locale.loading')}</p> : null}
      {locales.isError ? <p role="alert">{t('locale.error')}</p> : null}
      {locales.data?.map((item) => (
        <button
          key={item.code}
          type="button"
          aria-pressed={locale === item.code || locale.startsWith(`${item.code}-`)}
          className={secondaryButtonClass}
          onClick={() => setLocale(item.code)}
        >
          {t(item.labelKey)}
        </button>
      ))}
    </div>
  )
}
