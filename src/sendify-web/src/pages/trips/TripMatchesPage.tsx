import { useQuery } from '@tanstack/react-query'
import type { TFunction } from 'i18next'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router-dom'

import { getTrip, listTripMatches } from '../../api/endpoints.ts'
import { isApiRequestError } from '../../api/errors.ts'
import type { SendRequestResponse, SendRequestStatus, TripResponse, TripStatus } from '../../api/types.ts'
import { translateApiError } from '../../i18n/translateError.ts'
import { useUiStore } from '../../stores/uiStore.ts'
import { formatTravelDate, isTripExpired } from '../../trips/dates.ts'
import {
  cardClass,
  navLinkClass,
  primaryButtonClass,
  quietTextClass,
  secondaryButtonClass,
  skeletonBarClass,
  statusBadgeClass,
} from '../../ui/classes.ts'

const slowLoadMs = 4000

function statusTone(status: SendRequestStatus): string {
  if (status === 'Open') {
    return 'border-success text-success'
  }
  if (status === 'Matched') {
    return 'border-info text-info'
  }
  return 'border-line text-support'
}

function sortMatchesByDeadline(matches: SendRequestResponse[]): SendRequestResponse[] {
  return [...matches].sort((left, right) => {
    const byDeadline = left.deadline.localeCompare(right.deadline)
    if (byDeadline !== 0) {
      return byDeadline
    }
    return left.id.localeCompare(right.id)
  })
}

function isNotFoundError(error: unknown): boolean {
  return isApiRequestError(error) && (error.status === 404 || error.code === 'trip.not_found')
}

function tripStatusTone(status: TripStatus): string {
  if (status === 'Active') {
    return 'border-success text-success'
  }
  if (status === 'Occupied') {
    return 'border-warning text-warning'
  }
  return 'border-line text-support'
}

function loadErrorMessage(error: unknown, t: TFunction, online: boolean): string {
  if (!online) {
    return t('tripMatches.offlineBody')
  }
  if (!isApiRequestError(error) || error.code === 'network') {
    return t('errors.network')
  }
  return translateApiError(error, t)
}

export function TripMatchesPage() {
  const { t } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const { id } = useParams()
  const tripId = id ?? ''
  const [slow, setSlow] = useState(false)

  const tripQuery = useQuery({
    queryKey: ['trip', tripId],
    queryFn: () => getTrip(tripId),
    enabled: tripId.length > 0,
  })

  const matchesQuery = useQuery({
    queryKey: ['trip-matches', tripId],
    queryFn: () => listTripMatches(tripId),
    enabled: tripId.length > 0,
  })

  const pending = tripId.length === 0 ? false : tripQuery.isPending || matchesQuery.isPending
  const tripMissing = tripId.length === 0 || isNotFoundError(tripQuery.error)
  const matchesMissing = isNotFoundError(matchesQuery.error)
  const showNotFound = !pending && (tripMissing || matchesMissing)
  const loadError =
    !showNotFound && (tripQuery.isError || matchesQuery.isError)
      ? (tripQuery.error ?? matchesQuery.error)
      : null
  const matches = sortMatchesByDeadline(matchesQuery.data ?? [])
  const showList = tripQuery.isSuccess && matchesQuery.isSuccess && matches.length > 0
  const showEmpty = tripQuery.isSuccess && matchesQuery.isSuccess && matches.length === 0

  useEffect(() => {
    if (!pending) {
      return undefined
    }

    const timer = window.setTimeout(() => {
      setSlow(true)
    }, slowLoadMs)
    return () => {
      window.clearTimeout(timer)
    }
  }, [pending])

  function retry() {
    void tripQuery.refetch()
    void matchesQuery.refetch()
  }

  return (
    <section className="flex flex-col gap-4">
      <p className="text-label uppercase tracking-wide text-accent">{t('tripMatches.mode')}</p>
      <h1 className="text-title text-balance">{t('tripMatches.title')}</h1>
      <p className="max-w-2xl text-body">{t('tripMatches.body')}</p>
      <Link to="/traveler" className={`${navLinkClass} self-start`}>
        {t('tripMatches.backToTraveler')}
      </Link>

      {pending ? (
        <div className="flex flex-col gap-4" aria-busy="true" aria-live="polite">
          <p className="sr-only">{t('tripMatches.loading')}</p>
          {slow ? <p className={quietTextClass}>{t('tripMatches.slow')}</p> : null}
          <TripContextSkeleton />
          <MatchCardSkeleton />
          <MatchCardSkeleton />
        </div>
      ) : null}

      {showNotFound ? (
        <div className={`${cardClass} flex flex-col gap-3`}>
          <h2 className="text-body font-semibold">{t('tripMatches.notFoundTitle')}</h2>
          <p className="text-body">{t('tripMatches.notFoundBody')}</p>
          <Link to="/traveler" className={`${primaryButtonClass} w-full min-[600px]:w-fit`}>
            {t('tripMatches.backToTraveler')}
          </Link>
        </div>
      ) : null}

      {loadError ? (
        <div className={`${cardClass} flex flex-col gap-3`} role="alert">
          <h2 className="text-body font-semibold">
            {navigator.onLine ? t('tripMatches.errorTitle') : t('tripMatches.offlineTitle')}
          </h2>
          <p className="text-body">{loadErrorMessage(loadError, t, navigator.onLine)}</p>
          <button
            type="button"
            className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
            onClick={retry}
          >
            {t('tripMatches.retry')}
          </button>
        </div>
      ) : null}

      {tripQuery.data && !showNotFound && !loadError ? (
        <TripContextHeader trip={tripQuery.data} locale={locale} />
      ) : null}

      {showEmpty ? (
        <div className={`${cardClass} flex flex-col gap-3`}>
          <h2 className="text-body font-semibold">{t('tripMatches.emptyTitle')}</h2>
          <p className="text-body">{t('tripMatches.emptyBody')}</p>
          <Link to="/traveler" className={`${primaryButtonClass} w-full min-[600px]:w-fit`}>
            {t('tripMatches.backToTraveler')}
          </Link>
        </div>
      ) : null}

      {showList ? (
        <ul aria-label={t('tripMatches.listLabel')} className="flex flex-col gap-4">
          {matches.map((request) => (
            <li key={request.id}>
              <MatchCard request={request} locale={locale} />
            </li>
          ))}
        </ul>
      ) : null}
    </section>
  )
}

function TripContextSkeleton() {
  return (
    <div className={`${cardClass} flex flex-col gap-3`} aria-hidden="true">
      <div className={`${skeletonBarClass} w-1/3`} />
      <div className={`${skeletonBarClass} w-2/3`} />
      <div className={`${skeletonBarClass} w-1/2`} />
    </div>
  )
}

function MatchCardSkeleton() {
  return (
    <div className={`${cardClass} flex flex-col gap-3`} aria-hidden="true">
      <div className={`${skeletonBarClass} w-2/3`} />
      <div className={`${skeletonBarClass} w-full`} />
      <div className={`${skeletonBarClass} w-5/6`} />
      <div className={`${skeletonBarClass} w-1/2`} />
    </div>
  )
}

function TripContextHeader({ trip, locale }: { trip: TripResponse; locale: string }) {
  const { t } = useTranslation()
  const expired = isTripExpired(trip.expiresAt)
  const route = t('tripPost.routeValue', {
    fromCity: trip.fromCity,
    fromCountry: t(`tripPost.countries.${trip.fromCountry}`, { defaultValue: trip.fromCountry }),
    toCity: trip.toCity,
    toCountry: t(`tripPost.countries.${trip.toCountry}`, { defaultValue: trip.toCountry }),
  })

  return (
    <article className={`${cardClass} flex flex-col gap-3`} aria-label={t('tripMatches.tripContext')}>
      <p className="text-label uppercase tracking-wide text-accent">{t('tripMatches.tripContext')}</p>
      <div className="flex flex-wrap items-start justify-between gap-2">
        <h2 className="min-w-0 flex-1 text-body font-semibold text-balance">{route}</h2>
        <div className="flex flex-wrap gap-2">
          <span className={`${statusBadgeClass} ${tripStatusTone(trip.status)}`}>
            {t(`traveler.status.${trip.status}`)}
          </span>
          {expired ? (
            <span className={`${statusBadgeClass} border-danger text-danger`}>{t('traveler.expired')}</span>
          ) : null}
        </div>
      </div>
      <p className="text-body">
        <span className="text-label">{t('tripMatches.travelWindow')}: </span>
        {formatTravelDate(trip.travelDate, locale)}
      </p>
    </article>
  )
}

function MatchCard({ request, locale }: { request: SendRequestResponse; locale: string }) {
  const { t } = useTranslation()
  const route = t('sender.routeValue', {
    fromCity: request.fromCity,
    fromCountry: t(`sendRequest.countries.${request.fromCountry}`, { defaultValue: request.fromCountry }),
    toCity: request.toCity,
    toCountry: t(`sendRequest.countries.${request.toCountry}`, { defaultValue: request.toCountry }),
  })
  const hasDimensions =
    request.lengthCm !== null && request.widthCm !== null && request.heightCm !== null

  return (
    <article className={`${cardClass} flex flex-col gap-3`}>
      <div className="flex flex-wrap items-start justify-between gap-2">
        <h2 className="min-w-0 flex-1 text-body font-semibold text-balance">{route}</h2>
        <span className={`${statusBadgeClass} ${statusTone(request.status)}`}>
          {t(`sender.status.${request.status}`)}
        </span>
      </div>
      <p className="text-body">
        <span className="text-label">{t('tripMatches.deadline')}: </span>
        {formatTravelDate(request.deadline, locale)}
      </p>
      <p className="text-body">
        <span className="text-label">{t('tripMatches.parcel')}: </span>
        {t(`sendRequest.parcel.${request.parcelType}`)}
      </p>
      <p className="text-body">
        <span className="text-label">{t('tripMatches.weight')}: </span>
        {t('sender.weightValue', { weight: request.weightKg })}
      </p>
      {hasDimensions ? (
        <p className="text-body">
          <span className="text-label">{t('tripMatches.dimensions')}: </span>
          {t('sender.dimensionsValue', {
            length: request.lengthCm,
            width: request.widthCm,
            height: request.heightCm,
          })}
        </p>
      ) : null}
      {request.notes ? (
        <p className="text-body">
          <span className="text-label">{t('tripMatches.notes')}: </span>
          {request.notes}
        </p>
      ) : null}
    </article>
  )
}
