import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { useAuthStore } from '../stores/authStore.ts'
import { navLinkClass } from '../ui/classes.ts'

export function HomePage() {
  const { t } = useTranslation()
  const phoneLast4 = useAuthStore((state) => state.session?.phoneLast4)

  return (
    <section className="flex flex-col gap-4">
      <p className="text-sm font-semibold text-accent">{t('app.tagline')}</p>
      <h1 className="text-3xl font-semibold text-balance">{t('home.title')}</h1>
      <p className="max-w-2xl text-lg leading-relaxed">{t('home.body')}</p>
      {phoneLast4 ? (
        <>
          <p>{t('auth.signedInAs', { last4: phoneLast4 })}</p>
          <Link to="/dashboard" className={navLinkClass}>
            {t('home.continue')}
          </Link>
        </>
      ) : (
        <Link to="/login" className={navLinkClass}>
          {t('home.signIn')}
        </Link>
      )}
    </section>
  )
}
