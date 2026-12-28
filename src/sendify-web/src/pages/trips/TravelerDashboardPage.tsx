import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { changeTripStatus, listMyTrips } from '../../api/endpoints.ts'
import { isApiRequestError } from '../../api/errors.ts'
import type { TripResponse, TripStatus } from '../../api/types.ts'
import { translateApiError } from '../../i18n/translateError.ts'
import { useUiStore } from '../../stores/uiStore.ts'
import { formatMoney, formatTravelDate, isTripExpired } from '../../trips/dates.ts'
import {
  cardClass,
  primaryButtonClass,
  quietTextClass,
  secondaryButtonClass,
  skeletonBarClass,
  statusBadgeClass,
} from '../../ui/classes.ts'
import { CancelTripConfirm } from './CancelTripConfirm.tsx'

const myTripsQueryKey = ['my-trips'] as const
const slowLoadMs = 4000


function statusTone(status: TripStatus): string {
  if (status === 'Active') {
    return 'border-success text-success'
  }
  if (status === 'Occupied') {
    return 'border-warning text-warning'
  }
  return 'border-line text-support'
}

export function TravelerDashboardPage() {
  const { t } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const queryClient = useQueryClient()
  const [slow, setSlow] = useState(false)
  const [statusError, setStatusError] = useState<string | null>(null)
  const [pendingTripId, setPendingTripId] = useState<string | null>(null)
  const [cancelTrip, setCancelTrip] = useState<TripResponse | null>(null)

  const tripsQuery = useQuery({
    queryKey: myTripsQueryKey,
    queryFn: listMyTrips,
  })

  const statusMutation = useMutation({
    mutationFn: ({ id, status }: { id: string; status: TripStatus }) => changeTripStatus(id, status),
  })

  useEffect(() => {
    if (!tripsQuery.isPending) {
      return undefined
    }

    const timer = window.setTimeout(() => {
      setSlow(true)
    }, slowLoadMs)
    return () => {
      window.clearTimeout(timer)
    }
  }, [tripsQuery.isPending])

  function applyUpdatedTrip(updated: TripResponse) {
    queryClient.setQueryData<TripResponse[]>(myTripsQueryKey, (current) =>
      current?.map((trip) => (trip.id === updated.id ? updated : trip)),
    )
  }

  function updateStatus(trip: TripResponse, status: TripStatus) {
    if (statusMutation.isPending) {
      return
    }

    if (!navigator.onLine) {
      setStatusError(t('traveler.offlineBody'))
      return
    }

    setStatusError(null)
    setPendingTripId(trip.id)
    statusMutation.mutate(
      { id: trip.id, status },
      {
        onSuccess: (updated) => {
          applyUpdatedTrip(updated)
          setPendingTripId(null)
          setCancelTrip(null)
        },
        onError: (reason) => {
          setPendingTripId(null)
          if (!isApiRequestError(reason) || reason.code === 'network') {
            setStatusError(navigator.onLine ? t('traveler.statusNetwork') : t('traveler.offlineBody'))
            return
          }
          setStatusError(translateApiError(reason, t))
        },
      },
    )
  }

  const trips = tripsQuery.data ?? []
  const showList = tripsQuery.isSuccess && trips.length > 0
  const showEmpty = tripsQuery.isSuccess && trips.length === 0

  return (
    <section className="flex flex-col gap-4">
      <p className="text-label uppercase tracking-wide text-accent">{t('traveler.mode')}</p>
      <h1 className="text-title text-balance">{t('traveler.title')}</h1>
      <p className="max-w-2xl text-body">{t('traveler.body')}</p>

      {showEmpty ? null : (
        <Link to="/traveler/trips/new" className={`${primaryButtonClass} w-full min-[600px]:w-fit`}>
          {t('traveler.postTrip')}
        </Link>
      )}

      {tripsQuery.isPending ? (
        <div className="flex flex-col gap-4" aria-busy="true" aria-live="polite">
          <p className="sr-only">{t('traveler.loading')}</p>
          {slow ? <p className={quietTextClass}>{t('traveler.slow')}</p> : null}
          <TripCardSkeleton />
          <TripCardSkeleton />
        </div>
      ) : null}

      {tripsQuery.isError ? (
        <div className={`${cardClass} flex flex-col gap-3`} role="alert">
          <h2 className="text-body font-semibold">
            {navigator.onLine ? t('traveler.errorTitle') : t('traveler.offlineTitle')}
          </h2>
          <p className="text-body">
            {navigator.onLine ? t('traveler.errorBody') : t('traveler.offlineBody')}
          </p>
          <button
            type="button"
            className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
            onClick={() => {
              void tripsQuery.refetch()
            }}
          >
            {t('traveler.retry')}
          </button>
        </div>
      ) : null}

      {showEmpty ? (
        <div className={`${cardClass} flex flex-col gap-3`}>
          <h2 className="text-body font-semibold">{t('traveler.emptyTitle')}</h2>
          <p className="text-body">{t('traveler.emptyBody')}</p>
          <Link to="/traveler/trips/new" className={`${primaryButtonClass} w-full min-[600px]:w-fit`}>
            {t('traveler.postTrip')}
          </Link>
        </div>
      ) : null}

      {statusError ? (
        <p role="alert" className="text-danger">
          {statusError}
        </p>
      ) : null}

      {showList ? (
        <ul aria-label={t('traveler.listLabel')} className="flex flex-col gap-4">
          {trips.map((trip) => (
            <li key={trip.id}>
              <TripCard
                trip={trip}
                locale={locale}
                pending={pendingTripId === trip.id}
                onToggle={() => {
                  updateStatus(trip, trip.status === 'Active' ? 'Occupied' : 'Active')
                }}
                onCancel={() => {
                  setStatusError(null)
                  setCancelTrip(trip)
                }}
              />
            </li>
          ))}
        </ul>
      ) : null}

      <CancelTripConfirm
        open={cancelTrip !== null}
        pending={statusMutation.isPending && cancelTrip !== null}
        onDismiss={() => {
          if (!statusMutation.isPending) {
            setCancelTrip(null)
          }
        }}
        onConfirm={() => {
          if (cancelTrip) {
            updateStatus(cancelTrip, 'Cancelled')
          }
        }}
      />
    </section>
  )
}

function TripCardSkeleton() {
  return (
    <div className={`${cardClass} flex flex-col gap-3`} aria-hidden="true">
      <div className={`${skeletonBarClass} w-2/3`} />
      <div className={`${skeletonBarClass} w-full`} />
      <div className={`${skeletonBarClass} w-5/6`} />
      <div className={`${skeletonBarClass} w-1/2`} />
    </div>
  )
}

function TripCard({
  trip,
  locale,
  pending,
  onToggle,
  onCancel,
}: {
  trip: TripResponse
  locale: string
  pending: boolean
  onToggle: () => void
  onCancel: () => void
}) {
  const { t } = useTranslation()
  const expired = isTripExpired(trip.expiresAt)
  const cancelled = trip.status === 'Cancelled'
  const canManage = !cancelled
  const toggleDisabled = pending || expired || cancelled
  const price = trip.priceNegotiable
    ? t('tripPost.negotiable')
    : trip.priceAmount !== null && trip.priceCurrency
      ? formatMoney(trip.priceAmount, trip.priceCurrency, locale)
      : t('tripPost.negotiable')
  const route = t('tripPost.routeValue', {
    fromCity: trip.fromCity,
    fromCountry: t(`tripPost.countries.${trip.fromCountry}`, { defaultValue: trip.fromCountry }),
    toCity: trip.toCity,
    toCountry: t(`tripPost.countries.${trip.toCountry}`, { defaultValue: trip.toCountry }),
  })

  return (
    <article className={`${cardClass} flex flex-col gap-3`} aria-busy={pending}>
      <div className="flex flex-wrap items-start justify-between gap-2">
        <h2 className="min-w-0 flex-1 text-body font-semibold text-balance">{route}</h2>
        <div className="flex flex-wrap gap-2">
          <span className={`${statusBadgeClass} ${statusTone(trip.status)}`}>
            {t(`traveler.status.${trip.status}`)}
          </span>
          {expired ? (
            <span className={`${statusBadgeClass} border-danger text-danger`}>{t('traveler.expired')}</span>
          ) : null}
        </div>
      </div>
      <p className="text-body">
        <span className="text-label">{t('traveler.date')}: </span>
        {formatTravelDate(trip.travelDate, locale)}
      </p>
      <p className="text-body">
        <span className="text-label">{t('traveler.capacity')}: </span>
        {t('tripPost.capacityValue', {
          types: trip.acceptedParcelTypes.map((type) => t(`tripPost.parcel.${type}`)).join(', '),
          weight: trip.maxWeightKg,
        })}
      </p>
      <p className="text-body">
        <span className="text-label">{t('traveler.price')}: </span>
        {price}
      </p>
      <p className="text-body">
        <span className="text-label">{t('traveler.channels')}: </span>
        {trip.contactChannels.map((channel) => t(`tripPost.channel.${channel}`)).join(', ')}
      </p>
      {trip.notes ? (
        <p className="text-body">
          <span className="text-label">{t('traveler.notes')}: </span>
          {trip.notes}
        </p>
      ) : null}
      {expired && !cancelled ? <p className={quietTextClass}>{t('traveler.expiredHint')}</p> : null}
      {cancelled ? <p className={quietTextClass}>{t('traveler.cancelledNote')}</p> : null}
      <div className="flex flex-col gap-3 min-[600px]:flex-row">
        <Link
          to={`/traveler/trips/${trip.id}/matches`}
          className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
        >
          {t('traveler.viewMatches')}
        </Link>
        {canManage ? (
          <>
            <button
              type="button"
              className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
              disabled={toggleDisabled}
              onClick={onToggle}
            >
              {trip.status === 'Active' ? t('traveler.markOccupied') : t('traveler.markActive')}
            </button>
            <button
              type="button"
              className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
              disabled={pending}
              onClick={onCancel}
            >
              {t('traveler.cancel')}
            </button>
          </>
        ) : null}
      </div>
    </article>
  )
}
