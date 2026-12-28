import { useQuery } from '@tanstack/react-query'
import { useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { NavLink, Outlet, useLocation } from 'react-router-dom'

import { useAuthStore } from '../stores/authStore.ts'
import { useUiStore } from '../stores/uiStore.ts'
import { TelegramMiniApp } from '../telegram/TelegramMiniApp.tsx'
import { applyTheme, watchSystemTheme } from '../theme/theme.ts'
import { BrandMark } from '../ui/BrandMark.tsx'
import { iconButtonClass, navLinkClass, popupClass } from '../ui/classes.ts'
import { AuthControls } from './AuthControls.tsx'
import { LanguageSwitcher } from './LanguageSwitcher.tsx'
import { ThemeSwitcher } from './ThemeSwitcher.tsx'
import { useDismiss } from './useDismiss.ts'
import { useMinWidth } from './useMinWidth.ts'

const wideHeaderMinWidth = 840

function MenuIcon({ open }: { open: boolean }) {
  return (
    <svg aria-hidden="true" viewBox="0 0 24 24" className="size-5" fill="none" stroke="currentColor" strokeWidth="1.75">
      {open ? (
        <path d="M6 6l12 12M18 6L6 18" />
      ) : (
        <path d="M4 7h16M4 12h16M4 17h16" />
      )}
    </svg>
  )
}

function MainNavLinks({ onNavigate }: { onNavigate?: () => void }) {
  const { t } = useTranslation()
  const status = useAuthStore((state) => state.status)

  return (
    <>
      <NavLink to="/" end className={navLinkClass} onClick={onNavigate}>
        {t('nav.home')}
      </NavLink>
      <NavLink to="/about" className={navLinkClass} onClick={onNavigate}>
        {t('nav.about')}
      </NavLink>
      {status === 'authenticated' ? (
        <NavLink to="/dashboard" className={navLinkClass} onClick={onNavigate}>
          {t('nav.dashboard')}
        </NavLink>
      ) : null}
    </>
  )
}

function MobileNav() {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const rootRef = useRef<HTMLDivElement>(null)
  const menuId = useId()

  useDismiss(open, rootRef, () => {
    setOpen(false)
  })

  return (
    <div ref={rootRef} className="relative">
      <button
        type="button"
        className={iconButtonClass}
        aria-expanded={open}
        aria-controls={menuId}
        aria-label={open ? t('nav.closeMenu') : t('nav.openMenu')}
        onClick={() => {
          setOpen((value) => !value)
        }}
      >
        <MenuIcon open={open} />
      </button>
      {open ? (
        <nav id={menuId} aria-label={t('nav.label')} className={`${popupClass} start-0 flex w-56 flex-col`}>
          <MainNavLinks
            onNavigate={() => {
              setOpen(false)
            }}
          />
        </nav>
      ) : null}
    </div>
  )
}

function Logo() {
  const { t } = useTranslation()

  return (
    <NavLink
      to="/"
      end
      aria-label={t('app.name')}
      className={`shrink-0 gap-2 text-body font-semibold ${navLinkClass}`}
    >
      <BrandMark />
      <span className="hidden min-[840px]:inline">{t('app.name')}</span>
    </NavLink>
  )
}

export function RootLayout() {
  const { t, ready } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const theme = useUiStore((state) => state.theme)
  const hydrate = useAuthStore((state) => state.hydrate)
  const location = useLocation()
  const wide = useMinWidth(wideHeaderMinWidth)
  const authChrome = location.pathname === '/login' || location.pathname.startsWith('/login/')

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

  useEffect(() => {
    applyTheme(theme)
  }, [theme])

  useEffect(() => {
    return watchSystemTheme(() => {
      if (useUiStore.getState().theme === 'system') {
        applyTheme('system')
      }
    })
  }, [])

  if (!ready) {
    return (
      <>
        <TelegramMiniApp />
        <main aria-busy="true" className="app-shell bg-paper" />
      </>
    )
  }

  return (
    <div className="app-shell bg-paper font-sans text-ink">
      <TelegramMiniApp />
      <header className="app-header border-b border-line">
        <div className="flex h-16 w-full items-center gap-1 ps-3 pe-3 min-[840px]:ps-4 min-[840px]:pe-4">
          <Logo />
          {authChrome ? null : wide ? (
            <nav aria-label={t('nav.label')} className="flex items-center gap-1">
              <MainNavLinks />
            </nav>
          ) : (
            <MobileNav />
          )}
          <div className="ms-auto flex items-center gap-1">
            <ThemeSwitcher showLabel={wide} />
            <LanguageSwitcher showLabel={wide || authChrome} />
            {authChrome ? null : <AuthControls />}
          </div>
        </div>
      </header>
      <main className="app-main ms-auto me-auto w-full max-w-3xl ps-4 pe-4 py-6 min-[840px]:ps-6 min-[840px]:pe-6">
        <Outlet />
      </main>
    </div>
  )
}
