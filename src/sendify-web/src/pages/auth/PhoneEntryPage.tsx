import { useMutation } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate } from 'react-router-dom'

import { sendRegistrationOtp } from '../../api/endpoints.ts'
import { messageKeyForCode } from '../../api/errors.ts'
import {
  callingCodeFor,
  defaultPhoneCountry,
  isPhoneCountry,
  otpCodeLength,
  parsePhone,
  phoneCountries,
  type PhoneCountry,
} from '../../auth/phone.ts'
import { translateApiError } from '../../i18n/translateError.ts'
import { readNavigatorLanguages } from '../../i18n/supportedLocales.ts'
import { useAuthStore } from '../../stores/authStore.ts'
import { useUiStore } from '../../stores/uiStore.ts'
import { fieldClass, fieldShellClass, navLinkClass, primaryButtonClass, quietTextClass } from '../../ui/classes.ts'

export function PhoneEntryPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const location = useLocation()
  const locale = useUiStore((state) => state.locale)
  const startPending = useAuthStore((state) => state.startPending)
  const telegramLinkPending = useAuthStore((state) => state.telegramLinkPending)
  const telegramBridgeError = useAuthStore((state) => state.telegramBridgeError)
  const [country, setCountry] = useState<PhoneCountry | ''>(() =>
    defaultPhoneCountry({
      locale: useUiStore.getState().locale,
      navigatorLanguages: readNavigatorLanguages(),
    }),
  )
  const [nationalNumber, setNationalNumber] = useState('')
  const [error, setError] = useState<string | null>(null)
  const sendCode = useMutation({
    mutationFn: (phoneNumber: string) => sendRegistrationOtp(phoneNumber),
  })

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const parsed = parsePhone(nationalNumber, country)
    if (!parsed.ok) {
      setError(t(messageKeyForCode(parsed.code)))
      return
    }

    setError(null)
    sendCode.mutate(parsed.e164, {
      onSuccess: (response) => {
        startPending({
          phoneE164: parsed.e164,
          phoneLast4: parsed.last4,
          expiresAt: response.expiresAt,
          sendsUsed: 1,
        })
        navigate('/login/verify', { state: location.state })
      },
      onError: (reason) => {
        setError(translateApiError(reason, t))
      },
    })
  }

  const callingCode = country ? callingCodeFor(country) : ''

  return (
    <section className="flex w-full max-w-xl flex-col gap-4">
      <Link to="/" className={`${navLinkClass} self-start`}>
        {t('phone.back')}
      </Link>
      <h1 className="text-title text-balance">{t('phone.title')}</h1>
      <p className="text-body">{t('phone.body', { length: otpCodeLength })}</p>
      <p className="text-body">{t('phone.accountNote')}</p>
      {telegramLinkPending ? <p className="text-body">{t('phone.telegramLinkNote')}</p> : null}
      {telegramBridgeError ? (
        <p role="alert" className="text-danger">
          {t(`errors.${telegramBridgeError}`, { defaultValue: t('phone.telegramBridgeError') })}
        </p>
      ) : null}
      <form className="flex flex-col gap-4" noValidate onSubmit={onSubmit}>
        <div className="flex flex-col gap-4 min-[600px]:flex-row min-[600px]:items-end min-[600px]:gap-0">
          <div className="flex min-w-0 flex-col gap-1 min-[600px]:w-56 min-[600px]:shrink-0">
            <label htmlFor="country-code" className="text-label">
              {t('phone.countryLabel')}
            </label>
            <select
              id="country-code"
              name="country"
              className={`${fieldClass} min-[600px]:rounded-e-none`}
              value={country}
              onChange={(event) => {
                const next = event.target.value
                setCountry(isPhoneCountry(next) ? next : '')
                setError(null)
              }}
            >
              <option value="">{t('phone.countryPlaceholder')}</option>
              {phoneCountries
                .map((item) => ({
                  ...item,
                  label: t('phone.countryOption', {
                    country: t(`phone.countries.${item.code}`),
                    callingCode: item.callingCode,
                  }),
                }))
                .sort((left, right) => left.label.localeCompare(right.label, locale))
                .map((item) => (
                  <option key={item.code} value={item.code}>
                    {item.label}
                  </option>
                ))}
            </select>
          </div>
          <div className="flex min-w-0 flex-1 flex-col gap-1">
            <label htmlFor="phone-number" className="text-label">
              {t('phone.numberLabel')}
            </label>
            <div className={`${fieldShellClass} min-[600px]:rounded-s-none min-[600px]:border-s-0`}>
              {callingCode ? (
                <span aria-hidden="true" className="shrink-0 text-body text-support">
                  {callingCode}
                </span>
              ) : null}
              <input
                id="phone-number"
                name="phone"
                type="tel"
                inputMode="tel"
                autoComplete="tel-national"
                autoCapitalize="none"
                className="min-w-0 flex-1 border-0 bg-transparent p-0 text-body text-ink outline-none"
                value={nationalNumber}
                aria-invalid={error ? true : undefined}
                aria-describedby={error ? 'phone-hint phone-error' : 'phone-hint'}
                onChange={(event) => {
                  setNationalNumber(event.target.value)
                  setError(null)
                }}
              />
            </div>
          </div>
        </div>
        <p id="phone-hint" className={quietTextClass}>
          {country
            ? t('phone.hint', { country: t(`phone.countries.${country}`), callingCode })
            : t('phone.hintEmpty')}
        </p>
        {error ? (
          <p id="phone-error" role="alert" className="text-danger">
            {error}
          </p>
        ) : null}
        <button type="submit" className={`${primaryButtonClass} w-full`} disabled={sendCode.isPending}>
          {sendCode.isPending ? t('phone.submitting') : t('phone.submit')}
        </button>
      </form>
    </section>
  )
}
