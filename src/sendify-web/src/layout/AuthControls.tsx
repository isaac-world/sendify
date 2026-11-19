import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { NavLink, useNavigate } from 'react-router-dom'

import { logout } from '../api/endpoints.ts'
import { translateApiError } from '../i18n/translateError.ts'
import { useAuthStore } from '../stores/authStore.ts'
import { navLinkClass, secondaryButtonClass } from '../ui/classes.ts'

export function AuthControls() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const status = useAuthStore((state) => state.status)
  const phoneLast4 = useAuthStore((state) => state.session?.phoneLast4)
  const clearLocalSession = useAuthStore((state) => state.clearLocalSession)
  const [error, setError] = useState<string | null>(null)
  const signOut = useMutation({
    mutationFn: logout,
    onSuccess: () => {
      clearLocalSession()
      setError(null)
      navigate('/')
    },
    onError: (reason) => {
      setError(translateApiError(reason, t))
    },
  })

  if (status === 'unknown') {
    return <p aria-busy="true">{t('auth.sessionLoading')}</p>
  }

  if (status !== 'authenticated' || !phoneLast4) {
    return (
      <NavLink to="/login" className={navLinkClass}>
        {t('nav.signIn')}
      </NavLink>
    )
  }

  return (
    <div className="flex flex-wrap items-center gap-3">
      <p>{t('auth.signedInAs', { last4: phoneLast4 })}</p>
      <button
        type="button"
        className={secondaryButtonClass}
        disabled={signOut.isPending}
        onClick={() => {
          signOut.mutate()
        }}
      >
        {signOut.isPending ? t('auth.signingOut') : t('auth.signOut')}
      </button>
      {error ? (
        <p role="alert" className="text-danger">
          {error}
        </p>
      ) : null}
    </div>
  )
}
