import { useTranslation } from 'react-i18next'

import { isLaunchCountry, launchCountries } from '../trips/tripForm.ts'
import { fieldClass } from './classes.ts'

export function CountrySelect({
  id,
  label,
  value,
  error,
  locale,
  countryLabelKey,
  onChange,
}: {
  id: string
  label: string
  value: string
  error?: string
  locale: string
  countryLabelKey: (code: string) => string
  onChange: (value: string) => void
}) {
  const { t } = useTranslation()
  const errorId = `${id}-error`

  return (
    <div className="flex flex-col gap-1">
      <label htmlFor={id} className="text-label">
        {label}
      </label>
      <select
        id={id}
        className={fieldClass}
        value={value}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? errorId : undefined}
        onChange={(event) => {
          onChange(isLaunchCountry(event.target.value) ? event.target.value : '')
        }}
      >
        {launchCountries
          .map((code) => ({ code, label: t(countryLabelKey(code)) }))
          .sort((left, right) => left.label.localeCompare(right.label, locale))
          .map((item) => (
            <option key={item.code} value={item.code}>
              {item.label}
            </option>
          ))}
      </select>
      {error ? (
        <p id={errorId} className="text-danger">
          {error}
        </p>
      ) : null}
    </div>
  )
}
