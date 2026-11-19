import { useQuery } from '@tanstack/react-query'
import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { NavLink, Outlet } from 'react-router-dom'

import { useAuthStore } from '../stores/authStore.ts'
import { useUiStore } from '../stores/uiStore.ts'
import { navLinkClass } from '../ui/classes.ts'
import { AuthControls } from './AuthControls.tsx'
import { LanguageSwitcher } from './LanguageSwitcher.tsx'

export function RootLayout() {
  const { t, ready } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const status = useAuthStore((state) => state.status)
  const hydrate = useAuthStore((state) => state.hydrate)

  useQuery({
    queryKey: ['auth-session'],
    queryFn: () => hydrate(),
    staleTime: Infinity,
    gcTime: Infinity,
    refetchOnMount: false,
    refetchOnReconnect: false,
    refetchOnWindowFocus: false,
    retry: false,
  })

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
          <NavLink to="/" end className={`text-lg font-semibold ${navLinkClass}`}>
            <span aria-hidden="true" className="me-2 inline-block size-2 rounded-full bg-accent" />
            {t('app.name')}
          </NavLink>
          <div className="flex flex-wrap items-center gap-4">
            <nav aria-label={t('nav.label')} className="flex flex-wrap gap-4">
              <NavLink to="/" end className={navLinkClass}>
                {t('nav.home')}
              </NavLink>
              <NavLink to="/about" className={navLinkClass}>
                {t('nav.about')}
              </NavLink>
              {status === 'authenticated' ? (
                <NavLink to="/dashboard" className={navLinkClass}>
                  {t('nav.dashboard')}
                </NavLink>
              ) : null}
            </nav>
            <LanguageSwitcher />
            <AuthControls />
          </div>
        </div>
      </header>
      <main className="ms-auto me-auto max-w-3xl ps-6 pe-6 py-8">
        <Outlet />
      </main>
    </div>
  )
}
