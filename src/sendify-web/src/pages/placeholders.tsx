import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { navLinkClass } from '../ui/classes.ts'

function Placeholder({
  title,
  body,
  children,
}: {
  title: string
  body: string
  children?: ReactNode
}) {
  const { t } = useTranslation()

  return (
    <section className="flex flex-col gap-4">
      <p className="text-label uppercase tracking-wide text-accent">{t('placeholder.badge')}</p>
      <h1 className="text-title text-balance">{title}</h1>
      <p className="max-w-2xl text-body">{body}</p>
      {children}
    </section>
  )
}

export function DashboardPlaceholder() {
  const { t } = useTranslation()

  return (
    <Placeholder title={t('dashboard.title')} body={t('dashboard.body')}>
      <nav aria-label={t('dashboard.linksLabel')} className="flex flex-col gap-3">
        <Link to="/traveler" className={navLinkClass}>
          {t('dashboard.travelerLink')}
        </Link>
        <Link to="/sender" className={navLinkClass}>
          {t('dashboard.senderLink')}
        </Link>
      </nav>
    </Placeholder>
  )
}

export function TravelerPlaceholder() {
  const { t } = useTranslation()
  return (
    <Placeholder title={t('traveler.title')} body={t('traveler.body')}>
      <Link to="/traveler/trips/new" className={navLinkClass}>
        {t('traveler.postTripLink')}
      </Link>
    </Placeholder>
  )
}

export function SenderPlaceholder() {
  const { t } = useTranslation()
  return <Placeholder title={t('sender.title')} body={t('sender.body')} />
}
