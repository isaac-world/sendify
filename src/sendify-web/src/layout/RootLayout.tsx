import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { NavLink, Outlet } from 'react-router-dom'

import { useSupportedLocales } from '../locales.ts'
import { useUiStore } from '../stores/uiStore.ts'

export function RootLayout() {
  const { t, ready } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const setLocale = useUiStore((state) => state.setLocale)
  const locales = useSupportedLocales()

  useEffect(() => {
    document.documentElement.lang = locale
    if (ready) {
      document.title = t('app.name')
    }
  }, [locale, ready, t])

  if (!ready) {
    return <main aria-busy="true" className="min-h-svh bg-paper" />
  }

  return (
    <div className="min-h-svh bg-paper font-sans text-ink">
      <header className="border-b border-line">
        <div className="ms-auto me-auto flex max-w-3xl flex-wrap items-center justify-between gap-4 ps-6 pe-6 py-4">
          <NavLink
            to="/"
            end
            className="text-lg font-semibold text-ink no-underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink focus-visible:ring-offset-2 focus-visible:ring-offset-paper"
          >
            <span aria-hidden="true" className="me-2 inline-block size-2 rounded-full bg-accent" />
            {t('app.name')}
          </NavLink>
          <nav aria-label={t('nav.label')} className="flex gap-4">
            <NavLink
              to="/"
              end
              className="rounded-sm text-ink no-underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink focus-visible:ring-offset-2 focus-visible:ring-offset-paper aria-[current=page]:text-accent aria-[current=page]:underline"
            >
              {t('nav.home')}
            </NavLink>
            <NavLink
              to="/about"
              className="rounded-sm text-ink no-underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink focus-visible:ring-offset-2 focus-visible:ring-offset-paper aria-[current=page]:text-accent aria-[current=page]:underline"
            >
              {t('nav.about')}
            </NavLink>
          </nav>
        </div>
      </header>
      <main className="ms-auto me-auto max-w-3xl ps-6 pe-6 py-8">
        <div
          role="group"
          aria-label={t('locale.label')}
          className="mb-8 flex flex-wrap gap-2"
        >
          {locales.isPending ? <p>{t('locale.loading')}</p> : null}
          {locales.isError ? (
            <p role="alert">{t('locale.error')}</p>
          ) : null}
          {locales.data?.map((item) => (
            <button
              key={item.code}
              type="button"
              aria-pressed={locale === item.code || locale.startsWith(`${item.code}-`)}
              className="min-h-11 border border-line bg-paper ps-3 pe-3 text-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink focus-visible:ring-offset-2 focus-visible:ring-offset-paper aria-pressed:border-accent aria-pressed:bg-accent aria-pressed:text-accent-ink"
              onClick={() => setLocale(item.code)}
            >
              {t(item.labelKey)}
            </button>
          ))}
        </div>
        <Outlet />
      </main>
    </div>
  )
}
