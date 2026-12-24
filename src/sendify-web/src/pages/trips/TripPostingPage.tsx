import { useMutation } from '@tanstack/react-query'
import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { postTrip } from '../../api/endpoints.ts'
import { isApiRequestError, messageKeyForCode } from '../../api/errors.ts'
import type { TripResponse } from '../../api/types.ts'
import { useUiStore } from '../../stores/uiStore.ts'
import { formatMoney, formatTravelDate, todayInBaku } from '../../trips/dates.ts'
import {
  contactChannels,
  emptyTripForm,
  isLaunchCountry,
  isTripCurrency,
  launchCountries,
  parcelTypes,
  toPostTripBody,
  tripCurrencies,
  tripErrorFields,
  validateTripForm,
  type TripFormErrors,
  type TripFormField,
  type TripFormValues,
} from '../../trips/tripForm.ts'
import { CityAutocomplete } from '../../ui/CityAutocomplete.tsx'
import {
  cardClass,
  choiceRowClass,
  fieldClass,
  fieldShellClass,
  navLinkClass,
  primaryButtonClass,
  quietTextClass,
  secondaryButtonClass,
  skeletonBarClass,
  textareaClass,
} from '../../ui/classes.ts'

const slowSubmitMs = 4000

function toggleValue<T extends string>(list: T[], value: T): T[] {
  return list.includes(value) ? list.filter((item) => item !== value) : [...list, value]
}

function firstErrorField(errors: TripFormErrors): TripFormField | null {
  const order: TripFormField[] = [
    'fromCity',
    'fromCountry',
    'toCity',
    'toCountry',
    'travelDate',
    'acceptedParcelTypes',
    'maxWeightKg',
    'priceAmount',
    'priceCurrency',
    'contactChannels',
    'email',
    'notes',
  ]
  return order.find((field) => errors[field]) ?? null
}

function fieldId(field: TripFormField): string {
  return `trip-${field}`
}

export function TripPostingPage() {
  const { t } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const today = useMemo(() => todayInBaku(), [])
  const [values, setValues] = useState<TripFormValues>(emptyTripForm)
  const [fieldErrors, setFieldErrors] = useState<TripFormErrors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [posted, setPosted] = useState<TripResponse | null>(null)
  const [slow, setSlow] = useState(false)

  const submit = useMutation({
    mutationFn: (body: ReturnType<typeof toPostTripBody>) => postTrip(body),
  })

  useEffect(() => {
    if (!submit.isPending) {
      return undefined
    }

    const timer = window.setTimeout(() => {
      setSlow(true)
    }, slowSubmitMs)
    return () => {
      window.clearTimeout(timer)
    }
  }, [submit.isPending])

  function update<K extends TripFormField>(field: K, value: TripFormValues[K]) {
    setValues((current) => ({ ...current, [field]: value }))
    setFieldErrors((current) => {
      if (!current[field]) {
        return current
      }

      const next = { ...current }
      delete next[field]
      return next
    })
    setFormError(null)
  }

  function applyApiErrors(reason: unknown) {
    if (!isApiRequestError(reason)) {
      setFormError(t('tripPost.network'))
      return
    }

    if (reason.code === 'network') {
      setFormError(navigator.onLine ? t('tripPost.network') : t('tripPost.offline'))
      return
    }

    const nextFields: TripFormErrors = {}
    const general: string[] = []
    for (const item of reason.errors) {
      const message = t(messageKeyForCode(item.code), { defaultValue: t('errors.unexpected.error') })
      const field = tripErrorFields[item.code]
      if (field) {
        nextFields[field] = message
      } else if (!general.includes(message)) {
        general.push(message)
      }
    }

    setFieldErrors(nextFields)
    setFormError(general.length > 0 ? general.join(' ') : t('tripPost.formError'))
    const first = firstErrorField(nextFields)
    if (first) {
      document.getElementById(fieldId(first))?.focus()
    }
  }

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (submit.isPending) {
      return
    }

    if (!navigator.onLine) {
      setFormError(t('tripPost.offline'))
      return
    }

    const errors = validateTripForm(values, today, t)
    if (Object.keys(errors).length > 0) {
      setFieldErrors(errors)
      setFormError(t('tripPost.formError'))
      const first = firstErrorField(errors)
      if (first) {
        document.getElementById(fieldId(first))?.focus()
      }
      return
    }

    setFieldErrors({})
    setFormError(null)
    setSlow(false)
    submit.mutate(toPostTripBody(values), {
      onSuccess: (trip) => {
        setSlow(false)
        setPosted(trip)
      },
      onError: (reason) => {
        setSlow(false)
        applyApiErrors(reason)
      },
    })
  }

  if (posted) {
    return <TripPostedSummary trip={posted} locale={locale} onPostAnother={() => {
      setPosted(null)
      setValues(emptyTripForm())
      setFieldErrors({})
      setFormError(null)
      submit.reset()
    }} />
  }

  const pending = submit.isPending
  const emailSelected = values.contactChannels.includes('Email')

  return (
    <section className="flex flex-col gap-4">
      <p className="text-label uppercase tracking-wide text-accent">{t('tripPost.mode')}</p>
      <h1 className="text-title text-balance">{t('tripPost.title')}</h1>
      <p className="max-w-2xl text-body">{t('tripPost.body')}</p>
      <form className={`${cardClass} flex flex-col gap-4`} noValidate onSubmit={onSubmit} aria-busy={pending}>
        {pending ? (
          <div className="flex flex-col gap-2" aria-hidden="true">
            <div className={`${skeletonBarClass} w-2/3`} />
            <div className={`${skeletonBarClass} w-full`} />
            <div className={`${skeletonBarClass} w-5/6`} />
          </div>
        ) : null}
        <p className="sr-only" aria-live="polite">
          {pending ? t('tripPost.loading') : ''}
        </p>
        {slow ? <p className={quietTextClass}>{t('tripPost.slow')}</p> : null}

        <fieldset className="flex flex-col gap-4" disabled={pending}>
          <legend className="sr-only">{t('tripPost.routeLegend')}</legend>
          <CityAutocomplete
            id="trip-fromCity"
            label={t('tripPost.fromCity')}
            value={values.fromCity}
            error={fieldErrors.fromCity}
            hintId="trip-city-hint"
            disabled={pending}
            onChange={(value) => {
              update('fromCity', value)
            }}
          />
          <CountrySelect
            id="trip-fromCountry"
            label={t('tripPost.fromCountry')}
            value={values.fromCountry}
            error={fieldErrors.fromCountry}
            locale={locale}
            onChange={(value) => {
              update('fromCountry', value)
            }}
          />
          <CityAutocomplete
            id="trip-toCity"
            label={t('tripPost.toCity')}
            value={values.toCity}
            error={fieldErrors.toCity}
            hintId="trip-city-hint"
            disabled={pending}
            onChange={(value) => {
              update('toCity', value)
            }}
          />
          <CountrySelect
            id="trip-toCountry"
            label={t('tripPost.toCountry')}
            value={values.toCountry}
            error={fieldErrors.toCountry}
            locale={locale}
            onChange={(value) => {
              update('toCountry', value)
            }}
          />
          <p id="trip-city-hint" className={quietTextClass}>
            {t('tripPost.cityHint')}
          </p>
        </fieldset>

        <div className="flex flex-col gap-1">
          <label htmlFor="trip-travelDate" className="text-label">
            {t('tripPost.travelDate')}
          </label>
          <input
            id="trip-travelDate"
            name="travelDate"
            type="date"
            min={today}
            className={fieldClass}
            value={values.travelDate}
            disabled={pending}
            aria-invalid={fieldErrors.travelDate ? true : undefined}
            aria-describedby={fieldErrors.travelDate ? 'trip-date-hint trip-travelDate-error' : 'trip-date-hint'}
            onChange={(event) => {
              update('travelDate', event.target.value)
            }}
          />
          <p id="trip-date-hint" className={quietTextClass}>
            {t('tripPost.travelDateHint')}
          </p>
          {fieldErrors.travelDate ? (
            <p id="trip-travelDate-error" className="text-danger">
              {fieldErrors.travelDate}
            </p>
          ) : null}
        </div>

        <fieldset className="flex flex-col gap-2" disabled={pending}>
          <legend className="text-label">{t('tripPost.parcelTypes')}</legend>
          <p id="trip-parcel-hint" className={quietTextClass}>
            {t('tripPost.parcelTypesHint')}
          </p>
          <div
            id="trip-acceptedParcelTypes"
            tabIndex={-1}
            aria-invalid={fieldErrors.acceptedParcelTypes ? true : undefined}
            aria-describedby={
              fieldErrors.acceptedParcelTypes ? 'trip-parcel-hint trip-parcel-error' : 'trip-parcel-hint'
            }
            className="flex flex-col"
          >
            {parcelTypes.map((type) => (
              <label key={type} className={choiceRowClass}>
                <input
                  type="checkbox"
                  className="size-5 accent-accent"
                  checked={values.acceptedParcelTypes.includes(type)}
                  onChange={() => {
                    update('acceptedParcelTypes', toggleValue(values.acceptedParcelTypes, type))
                  }}
                />
                <span>{t(`tripPost.parcel.${type}`)}</span>
              </label>
            ))}
          </div>
          {fieldErrors.acceptedParcelTypes ? (
            <p id="trip-parcel-error" className="text-danger">
              {fieldErrors.acceptedParcelTypes}
            </p>
          ) : null}
        </fieldset>

        <div className="flex flex-col gap-1">
          <label htmlFor="trip-maxWeightKg" className="text-label">
            {t('tripPost.maxWeight')}
          </label>
          <div className={fieldShellClass}>
            <input
              id="trip-maxWeightKg"
              name="maxWeightKg"
              type="number"
              inputMode="decimal"
              min="0.01"
              step="0.01"
              className="min-w-0 flex-1 border-0 bg-transparent p-0 text-body text-ink outline-none"
              value={values.maxWeightKg}
              disabled={pending}
              aria-invalid={fieldErrors.maxWeightKg ? true : undefined}
              aria-describedby={fieldErrors.maxWeightKg ? 'trip-maxWeightKg-error' : undefined}
              onChange={(event) => {
                update('maxWeightKg', event.target.value)
              }}
            />
            <span className="shrink-0 text-body text-support">{t('tripPost.weightUnit')}</span>
          </div>
          {fieldErrors.maxWeightKg ? (
            <p id="trip-maxWeightKg-error" className="text-danger">
              {fieldErrors.maxWeightKg}
            </p>
          ) : null}
        </div>

        <fieldset className="flex flex-col gap-3" disabled={pending}>
          <legend className="text-label">{t('tripPost.priceLegend')}</legend>
          <label className={choiceRowClass}>
            <input
              type="checkbox"
              className="size-5 accent-accent"
              checked={values.priceNegotiable}
              onChange={(event) => {
                update('priceNegotiable', event.target.checked)
              }}
            />
            <span>{t('tripPost.priceNegotiable')}</span>
          </label>
          {values.priceNegotiable ? null : (
            <div className="flex flex-col gap-4 min-[600px]:flex-row">
              <div className="flex min-w-0 flex-1 flex-col gap-1">
                <label htmlFor="trip-priceAmount" className="text-label">
                  {t('tripPost.priceAmount')}
                </label>
                <input
                  id="trip-priceAmount"
                  name="priceAmount"
                  type="number"
                  inputMode="decimal"
                  min="0.01"
                  step="0.01"
                  className={fieldClass}
                  value={values.priceAmount}
                  aria-invalid={fieldErrors.priceAmount ? true : undefined}
                  aria-describedby={fieldErrors.priceAmount ? 'trip-priceAmount-error' : undefined}
                  onChange={(event) => {
                    update('priceAmount', event.target.value)
                  }}
                />
                {fieldErrors.priceAmount ? (
                  <p id="trip-priceAmount-error" className="text-danger">
                    {fieldErrors.priceAmount}
                  </p>
                ) : null}
              </div>
              <div className="flex min-w-0 flex-col gap-1 min-[600px]:w-40">
                <label htmlFor="trip-priceCurrency" className="text-label">
                  {t('tripPost.priceCurrency')}
                </label>
                <select
                  id="trip-priceCurrency"
                  name="priceCurrency"
                  className={fieldClass}
                  value={values.priceCurrency}
                  aria-invalid={fieldErrors.priceCurrency ? true : undefined}
                  onChange={(event) => {
                    update('priceCurrency', isTripCurrency(event.target.value) ? event.target.value : 'AZN')
                  }}
                >
                  {tripCurrencies.map((currency) => (
                    <option key={currency} value={currency}>
                      {t(`tripPost.currencies.${currency}`)}
                    </option>
                  ))}
                </select>
              </div>
            </div>
          )}
        </fieldset>

        <fieldset className="flex flex-col gap-2" disabled={pending}>
          <legend className="text-label">{t('tripPost.contactChannels')}</legend>
          <p id="trip-channel-hint" className={quietTextClass}>
            {t('tripPost.contactChannelsHint')}
          </p>
          <div
            id="trip-contactChannels"
            tabIndex={-1}
            aria-invalid={fieldErrors.contactChannels ? true : undefined}
            aria-describedby={
              fieldErrors.contactChannels ? 'trip-channel-hint trip-channel-error' : 'trip-channel-hint'
            }
            className="flex flex-col"
          >
            {contactChannels.map((channel) => (
              <label key={channel} className={choiceRowClass}>
                <input
                  type="checkbox"
                  className="size-5 accent-accent"
                  checked={values.contactChannels.includes(channel)}
                  onChange={() => {
                    update('contactChannels', toggleValue(values.contactChannels, channel))
                  }}
                />
                <span>{t(`tripPost.channel.${channel}`)}</span>
              </label>
            ))}
          </div>
          {fieldErrors.contactChannels ? (
            <p id="trip-channel-error" className="text-danger">
              {fieldErrors.contactChannels}
            </p>
          ) : null}
        </fieldset>

        {emailSelected ? (
          <div className="flex flex-col gap-1">
            <label htmlFor="trip-email" className="text-label">
              {t('tripPost.email')}
            </label>
            <input
              id="trip-email"
              name="email"
              type="email"
              autoComplete="email"
              className={fieldClass}
              value={values.email}
              disabled={pending}
              aria-invalid={fieldErrors.email ? true : undefined}
              aria-describedby={fieldErrors.email ? 'trip-email-hint trip-email-error' : 'trip-email-hint'}
              onChange={(event) => {
                update('email', event.target.value)
              }}
            />
            <p id="trip-email-hint" className={quietTextClass}>
              {t('tripPost.emailHint')}
            </p>
            {fieldErrors.email ? (
              <p id="trip-email-error" className="text-danger">
                {fieldErrors.email}
              </p>
            ) : null}
          </div>
        ) : null}

        <div className="flex flex-col gap-1">
          <label htmlFor="trip-notes" className="text-label">
            {t('tripPost.notes')}
          </label>
          <textarea
            id="trip-notes"
            name="notes"
            className={textareaClass}
            value={values.notes}
            disabled={pending}
            aria-invalid={fieldErrors.notes ? true : undefined}
            aria-describedby={fieldErrors.notes ? 'trip-notes-hint trip-notes-error' : 'trip-notes-hint'}
            onChange={(event) => {
              update('notes', event.target.value)
            }}
          />
          <p id="trip-notes-hint" className={quietTextClass}>
            {t('tripPost.notesHint')}
          </p>
          {fieldErrors.notes ? (
            <p id="trip-notes-error" className="text-danger">
              {fieldErrors.notes}
            </p>
          ) : null}
        </div>

        {formError ? (
          <p role="alert" className="text-danger">
            {formError}
          </p>
        ) : null}

        <button type="submit" className={`${primaryButtonClass} w-full`} disabled={pending}>
          {pending ? t('tripPost.submitting') : t('tripPost.submit')}
        </button>
      </form>
      <Link to="/traveler" className={`${navLinkClass} self-start`}>
        {t('tripPost.backToTraveler')}
      </Link>
    </section>
  )
}

function CountrySelect({
  id,
  label,
  value,
  error,
  locale,
  onChange,
}: {
  id: string
  label: string
  value: string
  error?: string
  locale: string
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
          .map((code) => ({ code, label: t(`tripPost.countries.${code}`) }))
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

function TripPostedSummary({
  trip,
  locale,
  onPostAnother,
}: {
  trip: TripResponse
  locale: string
  onPostAnother: () => void
}) {
  const { t } = useTranslation()
  const price = trip.priceNegotiable
    ? t('tripPost.negotiable')
    : trip.priceAmount !== null && trip.priceCurrency
      ? formatMoney(trip.priceAmount, trip.priceCurrency, locale)
      : t('tripPost.negotiable')

  return (
    <section className="flex flex-col gap-4">
      <p className="text-label uppercase tracking-wide text-accent">{t('tripPost.mode')}</p>
      <h1 className="text-title text-balance">{t('tripPost.successTitle')}</h1>
      <p className="max-w-2xl text-body">{t('tripPost.successBody')}</p>
      <article className={`${cardClass} flex flex-col gap-3`}>
        <SummaryRow label={t('tripPost.summaryRoute')} value={t('tripPost.routeValue', {
          fromCity: trip.fromCity,
          fromCountry: t(`tripPost.countries.${trip.fromCountry}`),
          toCity: trip.toCity,
          toCountry: t(`tripPost.countries.${trip.toCountry}`),
        })} />
        <SummaryRow label={t('tripPost.summaryDate')} value={formatTravelDate(trip.travelDate, locale)} />
        <SummaryRow
          label={t('tripPost.summaryCapacity')}
          value={t('tripPost.capacityValue', {
            types: trip.acceptedParcelTypes.map((type) => t(`tripPost.parcel.${type}`)).join(', '),
            weight: trip.maxWeightKg,
          })}
        />
        <SummaryRow label={t('tripPost.summaryPrice')} value={price} />
        <SummaryRow
          label={t('tripPost.summaryChannels')}
          value={trip.contactChannels.map((channel) => t(`tripPost.channel.${channel}`)).join(', ')}
        />
        {trip.notes ? <SummaryRow label={t('tripPost.summaryNotes')} value={trip.notes} /> : null}
      </article>
      <div className="flex flex-col gap-3 min-[600px]:flex-row">
        <button type="button" className={`${primaryButtonClass} w-full min-[600px]:w-fit`} onClick={onPostAnother}>
          {t('tripPost.postAnother')}
        </button>
        <Link to="/traveler" className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}>
          {t('tripPost.backToTraveler')}
        </Link>
      </div>
    </section>
  )
}

function SummaryRow({ label, value }: { label: string; value: string }) {
  return (
    <p className="text-body">
      <span className="text-label">{label}: </span>
      {value}
    </p>
  )
}
