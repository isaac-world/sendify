import { useTranslation } from 'react-i18next'

export function AboutPage() {
  const { t } = useTranslation()

  return (
    <section className="flex flex-col gap-4">
      <h1 className="text-title text-balance">{t('about.title')}</h1>
      <p className="max-w-2xl text-body">{t('about.body')}</p>
    </section>
  )
}
