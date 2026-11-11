import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

export function NotFoundPage() {
  const { t } = useTranslation()

  return (
    <section className="flex flex-col gap-4">
      <h1 className="text-3xl font-semibold text-balance">{t('notFound.title')}</h1>
      <p className="max-w-2xl text-lg leading-relaxed">{t('notFound.body')}</p>
      <Link
        to="/"
        className="rounded-sm text-accent underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink focus-visible:ring-offset-2 focus-visible:ring-offset-paper"
      >
        {t('nav.home')}
      </Link>
    </section>
  )
}
