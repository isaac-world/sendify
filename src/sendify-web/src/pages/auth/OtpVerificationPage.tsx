import { useMutation } from '@tanstack/react-query'
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'

import { sendRegistrationOtp, verifyRegistrationOtp } from '../../api/endpoints.ts'
import { ApiRequestError, isApiRequestError } from '../../api/errors.ts'
import { formatRemaining } from '../../auth/countdown.ts'
import { otpCodeLength, otpMaxAttempts, otpMaxSendsPerHour } from '../../auth/phone.ts'
import { resendCooldownSeconds, useSecondCountdown } from '../../auth/resendCooldown.ts'
import { safeReturnPath } from '../../auth/returnPath.ts'
import { translateApiError } from '../../i18n/translateError.ts'
import { useAuthStore } from '../../stores/authStore.ts'
import { telegramInitDataForLink } from '../../telegram/sessionBridge.ts'
import { fieldClass, navLinkClass, primaryButtonClass, quietTextClass, secondaryButtonClass } from '../../ui/classes.ts'

function useCountdown(expiresAt: string | undefined) {
  const [now, setNow] = useState(() => Date.now())

  useEffect(() => {
    if (!expiresAt) {
      return undefined
    }

    const timer = window.setInterval(() => {
      setNow(Date.now())
    }, 1000)
    return () => {
      window.clearInterval(timer)
    }
  }, [expiresAt])

  if (!expiresAt) {
    return { expired: true, time: '0:00' }
  }

  return formatRemaining(expiresAt, now)
}

export function OtpVerificationPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const location = useLocation()
  const phoneLast4 = useAuthStore((state) => state.pendingOtp?.phoneLast4)
  const expiresAt = useAuthStore((state) => state.pendingOtp?.expiresAt)
  const sendsUsed = useAuthStore((state) => state.pendingOtp?.sendsUsed ?? 0)
  const noteResend = useAuthStore((state) => state.noteResend)
  const markRateLimited = useAuthStore((state) => state.markRateLimited)
  const applyTokens = useAuthStore((state) => state.applyTokens)
  const clearPending = useAuthStore((state) => state.clearPending)
  const remaining = useCountdown(expiresAt)
  const codeRef = useRef<HTMLInputElement>(null)
  const [code, setCode] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [locked, setLocked] = useState(false)
  const [resendGeneration, setResendGeneration] = useState(0)
  const resendWait = useSecondCountdown(resendCooldownSeconds, resendGeneration)
  const sendLimitReached = sendsUsed >= otpMaxSendsPerHour

  const resend = useMutation({
    mutationFn: () => {
      const pending = useAuthStore.getState().pendingOtp
      if (!pending) {
        return Promise.reject(new ApiRequestError(400, 'otp.not_found', [{ code: 'otp.not_found', message: '' }]))
      }

      if (pending.sendsUsed >= otpMaxSendsPerHour) {
        return Promise.reject(
          new ApiRequestError(429, 'otp.rate_limited', [{ code: 'otp.rate_limited', message: '' }]),
        )
      }

      return sendRegistrationOtp(pending.phoneE164)
    },
    onSuccess: (response) => {
      noteResend(response.expiresAt)
      setResendGeneration((value) => value + 1)
      setLocked(false)
      setError(null)
      setCode('')
      codeRef.current?.focus()
    },
    onError: (reason) => {
      if (isApiRequestError(reason) && reason.code === 'otp.rate_limited') {
        markRateLimited(otpMaxSendsPerHour)
      }
      setError(translateApiError(reason, t))
    },
  })

  const verify = useMutation({
    mutationFn: (nextCode: string) => {
      const pending = useAuthStore.getState().pendingOtp
      if (!pending) {
        return Promise.reject(new ApiRequestError(400, 'otp.not_found', [{ code: 'otp.not_found', message: '' }]))
      }

      const initData = telegramInitDataForLink(useAuthStore.getState().telegramLinkPending)
      return initData
        ? verifyRegistrationOtp(pending.phoneE164, nextCode, initData)
        : verifyRegistrationOtp(pending.phoneE164, nextCode)
    },
    onSuccess: (tokens) => {
      applyTokens(tokens)
      clearPending()
      navigate(safeReturnPath(location.state), { replace: true })
    },
    onError: (reason) => {
      if (isApiRequestError(reason) && reason.code === 'otp.locked') {
        setLocked(true)
      }
      setError(translateApiError(reason, t))
    },
  })

  useEffect(() => {
    codeRef.current?.focus()
  }, [])

  if (!phoneLast4 || !expiresAt) {
    return <Navigate to="/login" replace />
  }

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!/^[0-9]{6}$/.test(code)) {
      setError(t('errors.otp.code_invalid'))
      return
    }

    setError(null)
    verify.mutate(code)
  }

  const resendDisabled = sendLimitReached || resend.isPending || resendWait > 0
  const resendLabel = resend.isPending
    ? t('otp.resending')
    : resendWait > 0
      ? t('otp.resendIn', { seconds: resendWait })
      : t('otp.resend')

  return (
    <section className="flex max-w-md flex-col gap-4">
      <h1 className="text-title text-balance">{t('otp.title')}</h1>
      <p className="text-body">{t('otp.sentTo', { last4: phoneLast4 })}</p>
      <p className="text-body">{remaining.expired ? t('otp.expired') : t('otp.expiresIn', { time: remaining.time })}</p>
      <form className="flex flex-col gap-3" noValidate onSubmit={onSubmit}>
        <div className="flex flex-col gap-1">
          <label htmlFor="otp-code" className="text-label">
            {t('otp.codeLabel')}
          </label>
          <p id="otp-hint" className={quietTextClass}>
            {t('otp.hint')}
          </p>
          <input
            ref={codeRef}
            id="otp-code"
            name="code"
            type="text"
            inputMode="numeric"
            autoComplete="one-time-code"
            autoCapitalize="none"
            autoFocus
            spellCheck={false}
            maxLength={otpCodeLength}
            pattern="[0-9]{6}"
            className={`${fieldClass} mt-2 text-center tracking-[0.25em]`}
            value={code}
            aria-invalid={error ? true : undefined}
            aria-describedby={error ? 'otp-hint otp-error' : 'otp-hint'}
            disabled={locked || verify.isPending}
            onChange={(event) => {
              setCode(event.target.value.replace(/\D/g, '').slice(0, otpCodeLength))
            }}
          />
        </div>
        {error ? (
          <p id="otp-error" role="alert" className="text-danger">
            {error}
          </p>
        ) : null}
        <button type="submit" className={`${primaryButtonClass} w-full`} disabled={locked || verify.isPending}>
          {verify.isPending ? t('otp.submitting') : t('otp.submit')}
        </button>
      </form>
      <button
        type="button"
        className={`${secondaryButtonClass} w-full`}
        disabled={resendDisabled}
        onClick={() => {
          resend.mutate()
        }}
      >
        {resendLabel}
      </button>
      <div className="flex flex-col gap-1">
        <p className={quietTextClass}>{t('otp.attempts', { maxAttempts: otpMaxAttempts })}</p>
        <p className={quietTextClass}>
          {sendLimitReached
            ? t('otp.resendLimit', { max: otpMaxSendsPerHour })
            : t('otp.sendsUsed', { count: sendsUsed, max: otpMaxSendsPerHour })}
        </p>
      </div>
      <Link
        to="/login"
        className={`${navLinkClass} self-start`}
        onClick={() => {
          clearPending()
        }}
      >
        {t('otp.changeNumber')}
      </Link>
    </section>
  )
}
