import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { navLinkClass } from '../ui/classes.ts'

export function NotFoundPage() {
  const { t } = useTranslation()

  return (
    <section className="flex flex-col gap-4">
      <h1 className="text-title text-balance">{t('notFound.title')}</h1>
      <p className="max-w-2xl text-body">{t('notFound.body')}</p>
      <Link to="/" className={`${navLinkClass} self-start text-accent underline`}>
        {t('nav.home')}
      </Link>
    </section>
  )
}
