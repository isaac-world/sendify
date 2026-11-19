import { useMutation } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { useLocation, useNavigate } from 'react-router-dom'

import { sendRegistrationOtp } from '../../api/endpoints.ts'
import { messageKeyForCode } from '../../api/errors.ts'
import { otpCodeLength, parseAzerbaijanPhone } from '../../auth/phone.ts'
import { translateApiError } from '../../i18n/translateError.ts'
import { useAuthStore } from '../../stores/authStore.ts'
import { fieldClass, primaryButtonClass } from '../../ui/classes.ts'

export function PhoneEntryPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const location = useLocation()
  const startPending = useAuthStore((state) => state.startPending)
  const [nationalNumber, setNationalNumber] = useState('')
  const [error, setError] = useState<string | null>(null)
  const sendCode = useMutation({
    mutationFn: (phoneNumber: string) => sendRegistrationOtp(phoneNumber),
  })

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const parsed = parseAzerbaijanPhone(nationalNumber)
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

  return (
    <section className="flex max-w-md flex-col gap-4">
      <h1 className="text-3xl font-semibold text-balance">{t('phone.title')}</h1>
      <p className="text-lg leading-relaxed">{t('phone.body', { length: otpCodeLength })}</p>
      <form className="flex flex-col gap-4" noValidate onSubmit={onSubmit}>
        <div className="flex flex-col gap-2">
          <label htmlFor="country-code" className="font-semibold">
            {t('phone.countryLabel')}
          </label>
          <select id="country-code" name="country" className={fieldClass} defaultValue="AZ">
            <option value="AZ">{t('phone.countryOption')}</option>
          </select>
        </div>
        <div className="flex flex-col gap-2">
          <label htmlFor="phone-number" className="font-semibold">
            {t('phone.numberLabel')}
          </label>
          <input
            id="phone-number"
            name="phone"
            type="tel"
            inputMode="tel"
            autoComplete="tel-national"
            autoCapitalize="none"
            className={fieldClass}
            value={nationalNumber}
            aria-invalid={error ? true : undefined}
            aria-describedby={error ? 'phone-hint phone-error' : 'phone-hint'}
            onChange={(event) => {
              setNationalNumber(event.target.value)
            }}
          />
          <p id="phone-hint" className="text-sm leading-relaxed">
            {t('phone.hint')}
          </p>
        </div>
        {error ? (
          <p id="phone-error" role="alert" className="text-danger">
            {error}
          </p>
        ) : null}
        <button type="submit" className={primaryButtonClass} disabled={sendCode.isPending}>
          {sendCode.isPending ? t('phone.submitting') : t('phone.submit')}
        </button>
      </form>
    </section>
  )
}
