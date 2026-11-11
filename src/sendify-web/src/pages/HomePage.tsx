import { useTranslation } from 'react-i18next'

export function HomePage() {
  const { t } = useTranslation()

  return (
    <section className="flex flex-col gap-4">
      <p className="text-sm font-semibold text-accent">{t('app.tagline')}</p>
      <h1 className="text-3xl font-semibold text-balance">{t('home.title')}</h1>
      <p className="max-w-2xl text-lg leading-relaxed">{t('home.body')}</p>
    </section>
  )
}
