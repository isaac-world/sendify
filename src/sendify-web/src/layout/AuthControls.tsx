import { useMutation } from '@tanstack/react-query'
import { useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { NavLink, useNavigate } from 'react-router-dom'

import { logout } from '../api/endpoints.ts'
import { translateApiError } from '../i18n/translateError.ts'
import { useAuthStore } from '../stores/authStore.ts'
import { iconButtonClass, menuItemClass, menuTriggerClass, navLinkClass, popupClass } from '../ui/classes.ts'
import { useDismiss } from './useDismiss.ts'

function AccountIcon() {
  return (
    <svg aria-hidden="true" viewBox="0 0 24 24" className="size-5 shrink-0" fill="none" stroke="currentColor" strokeWidth="1.75">
      <circle cx="12" cy="8" r="3.25" />
      <path d="M5.5 19.25c1.2-2.7 3.5-4 6.5-4s5.3 1.3 6.5 4" />
    </svg>
  )
}

export function AuthControls() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const status = useAuthStore((state) => state.status)
  const phoneLast4 = useAuthStore((state) => state.session?.phoneLast4)
  const clearLocalSession = useAuthStore((state) => state.clearLocalSession)
  const [error, setError] = useState<string | null>(null)
  const [open, setOpen] = useState(false)
  const rootRef = useRef<HTMLDivElement>(null)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const menuId = useId()
  const signOut = useMutation({
    mutationFn: logout,
    onSuccess: () => {
      clearLocalSession()
      setError(null)
      setOpen(false)
      navigate('/')
    },
    onError: (reason) => {
      setError(translateApiError(reason, t))
    },
  })

  useDismiss(open, rootRef, () => {
    setOpen(false)
    triggerRef.current?.focus()
  })

  useEffect(() => {
    if (!open) {
      return
    }
    rootRef.current?.querySelector<HTMLElement>('[role="menuitem"]')?.focus()
  }, [open])

  if (status === 'unknown') {
    return (
      <span role="status" aria-live="polite" className={`${iconButtonClass} border-transparent`} aria-label={t('auth.sessionLoading')}>
        <span aria-hidden="true" className="size-2 animate-pulse rounded-full bg-line" />
      </span>
    )
  }

  if (status !== 'authenticated' || !phoneLast4) {
    return (
      <NavLink to="/login" className={navLinkClass}>
        {t('nav.signIn')}
      </NavLink>
    )
  }

  return (
    <div ref={rootRef} className="relative">
      <button
        ref={triggerRef}
        type="button"
        className={`${menuTriggerClass} px-2 min-[840px]:px-3`}
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={menuId}
        aria-label={t('auth.account')}
        onClick={() => {
          setOpen((value) => !value)
        }}
      >
        <AccountIcon />
        <span className="hidden min-[840px]:inline">{t('auth.account')}</span>
      </button>
      {open ? (
        <div
          role="menu"
          id={menuId}
          aria-label={t('auth.signedInAs', { last4: phoneLast4 })}
          className={`${popupClass} end-0 w-64`}
        >
          <p className="px-3 py-2 text-[14px] font-normal leading-snug text-support">
            {t('auth.signedInAs', { last4: phoneLast4 })}
          </p>
          {error ? (
            <p role="alert" className="px-3 pb-2 text-danger">
              {error}
            </p>
          ) : null}
          <button
            type="button"
            role="menuitem"
            className={menuItemClass}
            disabled={signOut.isPending}
            onClick={() => {
              signOut.mutate()
            }}
          >
            {signOut.isPending ? t('auth.signingOut') : t('auth.signOut')}
          </button>
        </div>
      ) : null}
    </div>
  )
}
