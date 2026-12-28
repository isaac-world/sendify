import { useMutation } from '@tanstack/react-query'
import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router-dom'

import { postSendRequest } from '../../api/endpoints.ts'
import { isApiRequestError, messageKeyForCode } from '../../api/errors.ts'
import {
  emptySendRequestForm,
  sendRequestErrorFields,
  toPostSendRequestBody,
  validateSendRequestForm,
  type SendRequestFormErrors,
  type SendRequestFormField,
  type SendRequestFormValues,
} from '../../sendRequests/sendRequestForm.ts'
import { useUiStore } from '../../stores/uiStore.ts'
import { todayInBaku } from '../../trips/dates.ts'
import { parcelTypes } from '../../trips/tripForm.ts'
import { CityAutocomplete } from '../../ui/CityAutocomplete.tsx'
import {
  cardClass,
  choiceRowClass,
  fieldClass,
  fieldShellClass,
  navLinkClass,
  primaryButtonClass,
  quietTextClass,
  skeletonBarClass,
  textareaClass,
} from '../../ui/classes.ts'
import { CountrySelect } from '../../ui/CountrySelect.tsx'

const slowSubmitMs = 4000

function firstErrorField(errors: SendRequestFormErrors): SendRequestFormField | null {
  const order: SendRequestFormField[] = [
    'fromCity',
    'fromCountry',
    'toCity',
    'toCountry',
    'deadline',
    'parcelType',
    'weightKg',
    'lengthCm',
    'widthCm',
    'heightCm',
    'notes',
  ]
  return order.find((field) => errors[field]) ?? null
}

function fieldId(field: SendRequestFormField): string {
  return `send-request-${field}`
}

export function SendRequestFormPage() {
  const { t } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const navigate = useNavigate()
  const today = useMemo(() => todayInBaku(), [])
  const [values, setValues] = useState<SendRequestFormValues>(emptySendRequestForm)
  const [fieldErrors, setFieldErrors] = useState<SendRequestFormErrors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [slow, setSlow] = useState(false)

  const submit = useMutation({
    mutationFn: (body: ReturnType<typeof toPostSendRequestBody>) => postSendRequest(body),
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

  function update<K extends SendRequestFormField>(field: K, value: SendRequestFormValues[K]) {
    setValues((current) => ({ ...current, [field]: value }))
    setFieldErrors((current) => {
      if (!current[field] && field !== 'lengthCm' && field !== 'widthCm' && field !== 'heightCm') {
        return current
      }

      const next = { ...current }
      delete next[field]
      if (field === 'lengthCm' || field === 'widthCm' || field === 'heightCm') {
        delete next.lengthCm
        delete next.widthCm
        delete next.heightCm
      }
      return next
    })
    setFormError(null)
  }

  function applyApiErrors(reason: unknown) {
    if (!isApiRequestError(reason)) {
      setFormError(t('sendRequest.network'))
      return
    }

    if (reason.code === 'network') {
      setFormError(navigator.onLine ? t('sendRequest.network') : t('sendRequest.offline'))
      return
    }

    const nextFields: SendRequestFormErrors = {}
    const general: string[] = []
    for (const item of reason.errors) {
      const message = t(messageKeyForCode(item.code), { defaultValue: t('errors.unexpected.error') })
      const field = sendRequestErrorFields[item.code]
      if (field) {
        nextFields[field] = message
        if (field === 'lengthCm') {
          nextFields.widthCm = message
          nextFields.heightCm = message
        }
      } else if (!general.includes(message)) {
        general.push(message)
      }
    }

    setFieldErrors(nextFields)
    setFormError(general.length > 0 ? general.join(' ') : t('sendRequest.formError'))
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
      setFormError(t('sendRequest.offline'))
      return
    }

    const errors = validateSendRequestForm(values, today, t)
    if (Object.keys(errors).length > 0) {
      setFieldErrors(errors)
      setFormError(t('sendRequest.formError'))
      const first = firstErrorField(errors)
      if (first) {
        document.getElementById(fieldId(first))?.focus()
      }
      return
    }

    setFieldErrors({})
    setFormError(null)
    setSlow(false)
    submit.mutate(toPostSendRequestBody(values), {
      onSuccess: () => {
        setSlow(false)
        navigate('/sender', { replace: true, state: { requestPosted: true } })
      },
      onError: (reason) => {
        setSlow(false)
        applyApiErrors(reason)
      },
    })
  }

  const pending = submit.isPending
  const dimensionsError = fieldErrors.lengthCm ?? fieldErrors.widthCm ?? fieldErrors.heightCm

  return (
    <section className="flex flex-col gap-4">
      <p className="text-label uppercase tracking-wide text-accent">{t('sendRequest.mode')}</p>
      <h1 className="text-title text-balance">{t('sendRequest.title')}</h1>
      <p className="max-w-2xl text-body">{t('sendRequest.body')}</p>
      <form className={`${cardClass} flex flex-col gap-4`} noValidate onSubmit={onSubmit} aria-busy={pending}>
        {pending ? (
          <div className="flex flex-col gap-2" aria-hidden="true">
            <div className={`${skeletonBarClass} w-2/3`} />
            <div className={`${skeletonBarClass} w-full`} />
            <div className={`${skeletonBarClass} w-5/6`} />
          </div>
        ) : null}
        <p className="sr-only" aria-live="polite">
          {pending ? t('sendRequest.loading') : ''}
        </p>
        {slow ? <p className={quietTextClass}>{t('sendRequest.slow')}</p> : null}

        <fieldset className="flex flex-col gap-4" disabled={pending}>
          <legend className="sr-only">{t('sendRequest.routeLegend')}</legend>
          <CityAutocomplete
            id="send-request-fromCity"
            label={t('sendRequest.fromCity')}
            value={values.fromCity}
            error={fieldErrors.fromCity}
            hintId="send-request-city-hint"
            disabled={pending}
            onChange={(value) => {
              update('fromCity', value)
            }}
          />
          <CountrySelect
            id="send-request-fromCountry"
            label={t('sendRequest.fromCountry')}
            value={values.fromCountry}
            error={fieldErrors.fromCountry}
            locale={locale}
            countryLabelKey={(code) => `sendRequest.countries.${code}`}
            onChange={(value) => {
              update('fromCountry', value)
            }}
          />
          <CityAutocomplete
            id="send-request-toCity"
            label={t('sendRequest.toCity')}
            value={values.toCity}
            error={fieldErrors.toCity}
            hintId="send-request-city-hint"
            disabled={pending}
            onChange={(value) => {
              update('toCity', value)
            }}
          />
          <CountrySelect
            id="send-request-toCountry"
            label={t('sendRequest.toCountry')}
            value={values.toCountry}
            error={fieldErrors.toCountry}
            locale={locale}
            countryLabelKey={(code) => `sendRequest.countries.${code}`}
            onChange={(value) => {
              update('toCountry', value)
            }}
          />
          <p id="send-request-city-hint" className={quietTextClass}>
            {t('sendRequest.cityHint')}
          </p>
        </fieldset>

        <div className="flex flex-col gap-1">
          <label htmlFor="send-request-deadline" className="text-label">
            {t('sendRequest.deadline')}
          </label>
          <input
            id="send-request-deadline"
            name="deadline"
            type="date"
            min={today}
            className={fieldClass}
            value={values.deadline}
            disabled={pending}
            aria-invalid={fieldErrors.deadline ? true : undefined}
            aria-describedby={
              fieldErrors.deadline ? 'send-request-date-hint send-request-deadline-error' : 'send-request-date-hint'
            }
            onChange={(event) => {
              update('deadline', event.target.value)
            }}
          />
          <p id="send-request-date-hint" className={quietTextClass}>
            {t('sendRequest.deadlineHint')}
          </p>
          {fieldErrors.deadline ? (
            <p id="send-request-deadline-error" className="text-danger">
              {fieldErrors.deadline}
            </p>
          ) : null}
        </div>

        <fieldset className="flex flex-col gap-2" disabled={pending}>
          <legend className="text-label">{t('sendRequest.parcelType')}</legend>
          <p id="send-request-parcel-hint" className={quietTextClass}>
            {t('sendRequest.parcelTypeHint')}
          </p>
          <div
            id="send-request-parcelType"
            tabIndex={-1}
            aria-invalid={fieldErrors.parcelType ? true : undefined}
            aria-describedby={
              fieldErrors.parcelType ? 'send-request-parcel-hint send-request-parcel-error' : 'send-request-parcel-hint'
            }
            className="flex flex-col"
          >
            {parcelTypes.map((type) => (
              <label key={type} className={choiceRowClass}>
                <input
                  type="radio"
                  name="parcelType"
                  className="size-5 accent-accent"
                  checked={values.parcelType === type}
                  onChange={() => {
                    update('parcelType', type)
                  }}
                />
                <span>{t(`sendRequest.parcel.${type}`)}</span>
              </label>
            ))}
          </div>
          {fieldErrors.parcelType ? (
            <p id="send-request-parcel-error" className="text-danger">
              {fieldErrors.parcelType}
            </p>
          ) : null}
        </fieldset>

        <div className="flex flex-col gap-1">
          <label htmlFor="send-request-weightKg" className="text-label">
            {t('sendRequest.weight')}
          </label>
          <div className={fieldShellClass}>
            <input
              id="send-request-weightKg"
              name="weightKg"
              type="number"
              inputMode="decimal"
              min="0.01"
              step="0.01"
              className="min-w-0 flex-1 border-0 bg-transparent p-0 text-body text-ink outline-none"
              value={values.weightKg}
              disabled={pending}
              aria-invalid={fieldErrors.weightKg ? true : undefined}
              aria-describedby={fieldErrors.weightKg ? 'send-request-weightKg-error' : undefined}
              onChange={(event) => {
                update('weightKg', event.target.value)
              }}
            />
            <span className="shrink-0 text-body text-support">{t('sendRequest.weightUnit')}</span>
          </div>
          {fieldErrors.weightKg ? (
            <p id="send-request-weightKg-error" className="text-danger">
              {fieldErrors.weightKg}
            </p>
          ) : null}
        </div>

        <fieldset className="flex flex-col gap-3" disabled={pending}>
          <legend className="text-label">{t('sendRequest.dimensionsLegend')}</legend>
          <p id="send-request-dimensions-hint" className={quietTextClass}>
            {t('sendRequest.dimensionsHint')}
          </p>
          <div className="grid grid-cols-1 gap-4 min-[600px]:grid-cols-3">
            <DimensionField
              id="send-request-lengthCm"
              name="lengthCm"
              label={t('sendRequest.length')}
              unit={t('sendRequest.dimensionUnit')}
              value={values.lengthCm}
              error={fieldErrors.lengthCm}
              hintId="send-request-dimensions-hint"
              onChange={(value) => {
                update('lengthCm', value)
              }}
            />
            <DimensionField
              id="send-request-widthCm"
              name="widthCm"
              label={t('sendRequest.width')}
              unit={t('sendRequest.dimensionUnit')}
              value={values.widthCm}
              error={fieldErrors.widthCm}
              hintId="send-request-dimensions-hint"
              onChange={(value) => {
                update('widthCm', value)
              }}
            />
            <DimensionField
              id="send-request-heightCm"
              name="heightCm"
              label={t('sendRequest.height')}
              unit={t('sendRequest.dimensionUnit')}
              value={values.heightCm}
              error={fieldErrors.heightCm}
              hintId="send-request-dimensions-hint"
              onChange={(value) => {
                update('heightCm', value)
              }}
            />
          </div>
          {dimensionsError ? (
            <p id="send-request-dimensions-error" className="text-danger">
              {dimensionsError}
            </p>
          ) : null}
        </fieldset>

        <div className="flex flex-col gap-1">
          <label htmlFor="send-request-notes" className="text-label">
            {t('sendRequest.notes')}
          </label>
          <textarea
            id="send-request-notes"
            name="notes"
            className={textareaClass}
            value={values.notes}
            disabled={pending}
            aria-invalid={fieldErrors.notes ? true : undefined}
            aria-describedby={fieldErrors.notes ? 'send-request-notes-hint send-request-notes-error' : 'send-request-notes-hint'}
            onChange={(event) => {
              update('notes', event.target.value)
            }}
          />
          <p id="send-request-notes-hint" className={quietTextClass}>
            {t('sendRequest.notesHint')}
          </p>
          {fieldErrors.notes ? (
            <p id="send-request-notes-error" className="text-danger">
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
          {pending ? t('sendRequest.submitting') : t('sendRequest.submit')}
        </button>
      </form>
      <Link to="/sender" className={`${navLinkClass} self-start`}>
        {t('sendRequest.backToSender')}
      </Link>
    </section>
  )
}

function DimensionField({
  id,
  name,
  label,
  unit,
  value,
  error,
  hintId,
  onChange,
}: {
  id: string
  name: string
  label: string
  unit: string
  value: string
  error?: string
  hintId: string
  onChange: (value: string) => void
}) {
  return (
    <div className="flex min-w-0 flex-col gap-1">
      <label htmlFor={id} className="text-label">
        {label}
      </label>
      <div className={fieldShellClass}>
        <input
          id={id}
          name={name}
          type="number"
          inputMode="decimal"
          min="0.01"
          step="0.01"
          className="min-w-0 flex-1 border-0 bg-transparent p-0 text-body text-ink outline-none"
          value={value}
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? `${hintId} send-request-dimensions-error` : hintId}
          onChange={(event) => {
            onChange(event.target.value)
          }}
        />
        <span className="shrink-0 text-body text-support">{unit}</span>
      </div>
    </div>
  )
}
