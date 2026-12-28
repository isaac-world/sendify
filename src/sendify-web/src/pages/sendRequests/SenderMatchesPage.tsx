import { useQuery } from '@tanstack/react-query'
import type { TFunction } from 'i18next'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router-dom'

import { getSendRequest, listSendRequestMatches } from '../../api/endpoints.ts'
import { isApiRequestError } from '../../api/errors.ts'
import type { SendRequestResponse, SendRequestStatus, TripResponse, TripStatus } from '../../api/types.ts'
import { ContactChannelSheet } from '../../contact/ContactChannelSheet.tsx'
import { translateApiError } from '../../i18n/translateError.ts'
import { useUiStore } from '../../stores/uiStore.ts'
import { formatMoney, formatTravelDate, isTripExpired } from '../../trips/dates.ts'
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

function requestStatusTone(status: SendRequestStatus): string {
  if (status === 'Open') {
    return 'border-success text-success'
  }
  if (status === 'Matched') {
    return 'border-info text-info'
  }
  return 'border-line text-support'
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

function sortMatchesByTravelDate(matches: TripResponse[]): TripResponse[] {
  return [...matches].sort((left, right) => {
    const byDate = left.travelDate.localeCompare(right.travelDate)
    if (byDate !== 0) {
      return byDate
    }
    return left.id.localeCompare(right.id)
  })
}

function isNotFoundError(error: unknown): boolean {
  return (
    isApiRequestError(error) &&
    (error.status === 404 || error.code === 'send_request.not_found' || error.code === 'trip.not_found')
  )
}

function loadErrorMessage(error: unknown, t: TFunction, online: boolean): string {
  if (!online) {
    return t('senderMatches.offlineBody')
  }
  if (!isApiRequestError(error) || error.code === 'network') {
    return t('errors.network')
  }
  return translateApiError(error, t)
}

function tripPrice(trip: TripResponse, locale: string, t: TFunction): string {
  if (trip.priceNegotiable) {
    return t('tripPost.negotiable')
  }
  if (trip.priceAmount !== null && trip.priceCurrency) {
    return formatMoney(trip.priceAmount, trip.priceCurrency, locale)
  }
  return t('senderMatches.free')
}

export function SenderMatchesPage() {
  const { t } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const { id } = useParams()
  const requestId = id ?? ''
  const [slow, setSlow] = useState(false)
  const [contactTrip, setContactTrip] = useState<TripResponse | null>(null)

  const requestQuery = useQuery({
    queryKey: ['send-request', requestId],
    queryFn: () => getSendRequest(requestId),
    enabled: requestId.length > 0,
  })

  const matchesQuery = useQuery({
    queryKey: ['send-request-matches', requestId],
    queryFn: () => listSendRequestMatches(requestId),
    enabled: requestId.length > 0,
  })

  const pending = requestId.length === 0 ? false : requestQuery.isPending || matchesQuery.isPending
  const requestMissing = requestId.length === 0 || isNotFoundError(requestQuery.error)
  const matchesMissing = isNotFoundError(matchesQuery.error)
  const showNotFound = !pending && (requestMissing || matchesMissing)
  const loadError =
    !showNotFound && (requestQuery.isError || matchesQuery.isError)
      ? (requestQuery.error ?? matchesQuery.error)
      : null
  const matches = sortMatchesByTravelDate(matchesQuery.data ?? [])
  const showList = requestQuery.isSuccess && matchesQuery.isSuccess && matches.length > 0
  const showEmpty = requestQuery.isSuccess && matchesQuery.isSuccess && matches.length === 0
  const requestClosed = requestQuery.data?.status === 'Closed'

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
    void requestQuery.refetch()
    void matchesQuery.refetch()
  }

  return (
    <section className="flex flex-col gap-4">
      <p className="text-label uppercase tracking-wide text-accent">{t('senderMatches.mode')}</p>
      <h1 className="text-title text-balance">{t('senderMatches.title')}</h1>
      <p className="max-w-2xl text-body">{t('senderMatches.body')}</p>
      <Link to="/sender" className={`${navLinkClass} self-start`}>
        {t('senderMatches.backToSender')}
      </Link>

      {pending ? (
        <div className="flex flex-col gap-4" aria-busy="true" aria-live="polite">
          <p className="sr-only">{t('senderMatches.loading')}</p>
          {slow ? <p className={quietTextClass}>{t('senderMatches.slow')}</p> : null}
          <RequestContextSkeleton />
          <MatchCardSkeleton />
          <MatchCardSkeleton />
        </div>
      ) : null}

      {showNotFound ? (
        <div className={`${cardClass} flex flex-col gap-3`}>
          <h2 className="text-body font-semibold">{t('senderMatches.notFoundTitle')}</h2>
          <p className="text-body">{t('senderMatches.notFoundBody')}</p>
          <Link to="/sender" className={`${primaryButtonClass} w-full min-[600px]:w-fit`}>
            {t('senderMatches.backToSender')}
          </Link>
        </div>
      ) : null}

      {loadError ? (
        <div className={`${cardClass} flex flex-col gap-3`} role="alert">
          <h2 className="text-body font-semibold">
            {navigator.onLine ? t('senderMatches.errorTitle') : t('senderMatches.offlineTitle')}
          </h2>
          <p className="text-body">{loadErrorMessage(loadError, t, navigator.onLine)}</p>
          <button
            type="button"
            className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
            onClick={retry}
          >
            {t('senderMatches.retry')}
          </button>
        </div>
      ) : null}

      {requestQuery.data && !showNotFound && !loadError ? (
        <RequestContextHeader request={requestQuery.data} locale={locale} />
      ) : null}

      {showEmpty ? (
        <div className={`${cardClass} flex flex-col gap-3`}>
          <h2 className="text-body font-semibold">{t('senderMatches.emptyTitle')}</h2>
          <p className="text-body">{t('senderMatches.emptyBody')}</p>
          <Link to="/sender" className={`${primaryButtonClass} w-full min-[600px]:w-fit`}>
            {t('senderMatches.backToSender')}
          </Link>
        </div>
      ) : null}

      {showList ? (
        <ul aria-label={t('senderMatches.listLabel')} className="flex flex-col gap-4">
          {matches.map((trip) => (
            <li key={trip.id}>
              <MatchTripCard
                trip={trip}
                locale={locale}
                requestClosed={requestClosed}
                onContact={() => {
                  setContactTrip(trip)
                }}
              />
            </li>
          ))}
        </ul>
      ) : null}

      <ContactChannelSheet
        key={contactTrip?.id ?? 'closed'}
        open={contactTrip !== null}
        trip={contactTrip}
        sendRequestId={requestId}
        onDismiss={() => {
          setContactTrip(null)
        }}
      />
    </section>
  )
}

function RequestContextSkeleton() {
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

function RequestContextHeader({ request, locale }: { request: SendRequestResponse; locale: string }) {
  const { t } = useTranslation()
  const route = t('sender.routeValue', {
    fromCity: request.fromCity,
    fromCountry: t(`sendRequest.countries.${request.fromCountry}`, { defaultValue: request.fromCountry }),
    toCity: request.toCity,
    toCountry: t(`sendRequest.countries.${request.toCountry}`, { defaultValue: request.toCountry }),
  })

  return (
    <article className={`${cardClass} flex flex-col gap-3`} aria-label={t('senderMatches.requestContext')}>
      <p className="text-label uppercase tracking-wide text-accent">{t('senderMatches.requestContext')}</p>
      <div className="flex flex-wrap items-start justify-between gap-2">
        <h2 className="min-w-0 flex-1 text-body font-semibold text-balance">{route}</h2>
        <span className={`${statusBadgeClass} ${requestStatusTone(request.status)}`}>
          {t(`sender.status.${request.status}`)}
        </span>
      </div>
      <p className="text-body">
        <span className="text-label">{t('senderMatches.deadline')}: </span>
        {formatTravelDate(request.deadline, locale)}
      </p>
      <p className="text-body">
        <span className="text-label">{t('senderMatches.parcel')}: </span>
        {t(`sendRequest.parcel.${request.parcelType}`)}
      </p>
      <p className="text-body">
        <span className="text-label">{t('senderMatches.weight')}: </span>
        {t('sender.weightValue', { weight: request.weightKg })}
      </p>
    </article>
  )
}

function MatchTripCard({
  trip,
  locale,
  requestClosed,
  onContact,
}: {
  trip: TripResponse
  locale: string
  requestClosed: boolean
  onContact: () => void
}) {
  const { t } = useTranslation()
  const expired = isTripExpired(trip.expiresAt)
  const canContact = trip.contactChannels.length > 0 && !requestClosed
  const route = t('tripPost.routeValue', {
    fromCity: trip.fromCity,
    fromCountry: t(`tripPost.countries.${trip.fromCountry}`, { defaultValue: trip.fromCountry }),
    toCity: trip.toCity,
    toCountry: t(`tripPost.countries.${trip.toCountry}`, { defaultValue: trip.toCountry }),
  })

  return (
    <article className={`${cardClass} flex flex-col gap-3`}>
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
        <span className="text-label">{t('senderMatches.date')}: </span>
        {formatTravelDate(trip.travelDate, locale)}
      </p>
      <p className="text-body">
        <span className="text-label">{t('senderMatches.capacity')}: </span>
        {t('tripPost.capacityValue', {
          types: trip.acceptedParcelTypes.map((type) => t(`tripPost.parcel.${type}`)).join(', '),
          weight: trip.maxWeightKg,
        })}
      </p>
      <p className="text-body">
        <span className="text-label">{t('senderMatches.price')}: </span>
        {tripPrice(trip, locale, t)}
      </p>
      <p className="text-body">
        <span className="text-label">{t('senderMatches.phone')}: </span>
        {t('senderMatches.phoneValue', { last4: trip.travelerPhoneLast4 })}
      </p>
      {trip.notes ? (
        <p className="text-body">
          <span className="text-label">{t('senderMatches.notes')}: </span>
          {trip.notes}
        </p>
      ) : null}
      {expired ? <p className={quietTextClass}>{t('traveler.expiredHint')}</p> : null}
      {requestClosed ? <p className={quietTextClass}>{t('senderMatches.closedContact')}</p> : null}
      {!requestClosed && trip.contactChannels.length === 0 ? (
        <p className={quietTextClass}>{t('senderMatches.contactUnavailable')}</p>
      ) : null}
      {canContact ? (
        <div className="flex flex-col gap-3 min-[600px]:flex-row">
          <button
            type="button"
            className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
            onClick={onContact}
          >
            {t('senderMatches.contact')}
          </button>
        </div>
      ) : null}
    </article>
  )
}
