import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { useAuthStore } from '../stores/authStore.ts'
import { primaryButtonClass } from '../ui/classes.ts'

export function HomePage() {
  const { t } = useTranslation()
  const status = useAuthStore((state) => state.status)
  const signedIn = status === 'authenticated'

  return (
    <section className="flex flex-col items-start gap-4 py-4">
      <h1 className="text-title text-balance">{t('home.title')}</h1>
      <p className="max-w-2xl text-body">{t('app.tagline')}</p>
      {status === 'unknown' ? (
        <p aria-busy="true" className="text-lg">
          {t('auth.sessionLoading')}
        </p>
      ) : (
        <Link to={signedIn ? '/dashboard' : '/login'} className={`${primaryButtonClass} w-full min-[600px]:w-fit`}>
          {signedIn ? t('home.continue') : t('home.signIn')}
        </Link>
      )}
    </section>
  )
}
