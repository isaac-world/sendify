import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation } from 'react-router-dom'

import { navLinkClass, primaryButtonClass } from '../ui/classes.ts'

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

function requestPostedFromState(state: unknown): boolean {
  return typeof state === 'object' && state !== null && 'requestPosted' in state && state.requestPosted === true
}

export function SenderPlaceholder() {
  const { t } = useTranslation()
  const location = useLocation()
  const posted = requestPostedFromState(location.state)

  return (
    <Placeholder title={t('sender.title')} body={t('sender.body')}>
      {posted ? (
        <p role="status" className="text-body text-success">
          {t('sender.posted')}
        </p>
      ) : null}
      <Link to="/sender/requests/new" className={`${primaryButtonClass} w-full min-[600px]:w-fit`}>
        {t('sender.postRequestLink')}
      </Link>
    </Placeholder>
  )
}
