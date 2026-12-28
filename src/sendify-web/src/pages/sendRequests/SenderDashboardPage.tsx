import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation } from 'react-router-dom'

import { closeSendRequest, listMySendRequests } from '../../api/endpoints.ts'
import { isApiRequestError } from '../../api/errors.ts'
import type { SendRequestResponse, SendRequestStatus } from '../../api/types.ts'
import { translateApiError } from '../../i18n/translateError.ts'
import { useUiStore } from '../../stores/uiStore.ts'
import { formatTravelDate } from '../../trips/dates.ts'
import {
  cardClass,
  primaryButtonClass,
  quietTextClass,
  secondaryButtonClass,
  skeletonBarClass,
  statusBadgeClass,
} from '../../ui/classes.ts'
import { CloseSendRequestConfirm } from './CloseSendRequestConfirm.tsx'

const mySendRequestsQueryKey = ['my-send-requests'] as const
const slowLoadMs = 4000

function requestPostedFromState(state: unknown): boolean {
  return typeof state === 'object' && state !== null && 'requestPosted' in state && state.requestPosted === true
}

function statusTone(status: SendRequestStatus): string {
  if (status === 'Open') {
    return 'border-success text-success'
  }
  if (status === 'Matched') {
    return 'border-info text-info'
  }
  return 'border-line text-support'
}

export function SenderDashboardPage() {
  const { t } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const location = useLocation()
  const queryClient = useQueryClient()
  const posted = requestPostedFromState(location.state)
  const [slow, setSlow] = useState(false)
  const [statusError, setStatusError] = useState<string | null>(null)
  const [pendingRequestId, setPendingRequestId] = useState<string | null>(null)
  const [closeRequest, setCloseRequest] = useState<SendRequestResponse | null>(null)

  const requestsQuery = useQuery({
    queryKey: mySendRequestsQueryKey,
    queryFn: listMySendRequests,
  })

  const closeMutation = useMutation({
    mutationFn: (id: string) => closeSendRequest(id),
  })

  useEffect(() => {
    if (!requestsQuery.isPending) {
      return undefined
    }

    const timer = window.setTimeout(() => {
      setSlow(true)
    }, slowLoadMs)
    return () => {
      window.clearTimeout(timer)
    }
  }, [requestsQuery.isPending])

  function applyUpdatedRequest(updated: SendRequestResponse) {
    queryClient.setQueryData<SendRequestResponse[]>(mySendRequestsQueryKey, (current) =>
      current?.map((request) => (request.id === updated.id ? updated : request)),
    )
  }

  function confirmClose(request: SendRequestResponse) {
    if (closeMutation.isPending) {
      return
    }

    if (!navigator.onLine) {
      setStatusError(t('sender.offlineBody'))
      return
    }

    setStatusError(null)
    setPendingRequestId(request.id)
    closeMutation.mutate(request.id, {
      onSuccess: (updated) => {
        applyUpdatedRequest(updated)
        setPendingRequestId(null)
        setCloseRequest(null)
      },
      onError: (reason) => {
        setPendingRequestId(null)
        if (!isApiRequestError(reason) || reason.code === 'network') {
          setStatusError(navigator.onLine ? t('sender.statusNetwork') : t('sender.offlineBody'))
          return
        }
        setStatusError(translateApiError(reason, t))
      },
    })
  }

  const requests = requestsQuery.data ?? []
  const showList = requestsQuery.isSuccess && requests.length > 0
  const showEmpty = requestsQuery.isSuccess && requests.length === 0

  return (
    <section className="flex flex-col gap-4">
      <p className="text-label uppercase tracking-wide text-accent">{t('sender.mode')}</p>
      <h1 className="text-title text-balance">{t('sender.title')}</h1>
      <p className="max-w-2xl text-body">{t('sender.body')}</p>

      {posted ? (
        <p role="status" className="text-body text-success">
          {t('sender.posted')}
        </p>
      ) : null}

      {showEmpty ? null : (
        <Link to="/sender/requests/new" className={`${primaryButtonClass} w-full min-[600px]:w-fit`}>
          {t('sender.postRequestLink')}
        </Link>
      )}

      {requestsQuery.isPending ? (
        <div className="flex flex-col gap-4" aria-busy="true" aria-live="polite">
          <p className="sr-only">{t('sender.loading')}</p>
          {slow ? <p className={quietTextClass}>{t('sender.slow')}</p> : null}
          <RequestCardSkeleton />
          <RequestCardSkeleton />
        </div>
      ) : null}

      {requestsQuery.isError ? (
        <div className={`${cardClass} flex flex-col gap-3`} role="alert">
          <h2 className="text-body font-semibold">
            {navigator.onLine ? t('sender.errorTitle') : t('sender.offlineTitle')}
          </h2>
          <p className="text-body">
            {navigator.onLine ? t('sender.errorBody') : t('sender.offlineBody')}
          </p>
          <button
            type="button"
            className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
            onClick={() => {
              void requestsQuery.refetch()
            }}
          >
            {t('sender.retry')}
          </button>
        </div>
      ) : null}

      {showEmpty ? (
        <div className={`${cardClass} flex flex-col gap-3`}>
          <h2 className="text-body font-semibold">{t('sender.emptyTitle')}</h2>
          <p className="text-body">{t('sender.emptyBody')}</p>
          <Link to="/sender/requests/new" className={`${primaryButtonClass} w-full min-[600px]:w-fit`}>
            {t('sender.postRequestLink')}
          </Link>
        </div>
      ) : null}

      {statusError ? (
        <p role="alert" className="text-danger">
          {statusError}
        </p>
      ) : null}

      {showList ? (
        <ul aria-label={t('sender.listLabel')} className="flex flex-col gap-4">
          {requests.map((request) => (
            <li key={request.id}>
              <RequestCard
                request={request}
                locale={locale}
                pending={pendingRequestId === request.id}
                onClose={() => {
                  setStatusError(null)
                  setCloseRequest(request)
                }}
              />
            </li>
          ))}
        </ul>
      ) : null}

      <CloseSendRequestConfirm
        open={closeRequest !== null}
        pending={closeMutation.isPending && closeRequest !== null}
        onDismiss={() => {
          if (!closeMutation.isPending) {
            setCloseRequest(null)
          }
        }}
        onConfirm={() => {
          if (closeRequest) {
            confirmClose(closeRequest)
          }
        }}
      />
    </section>
  )
}

function RequestCardSkeleton() {
  return (
    <div className={`${cardClass} flex flex-col gap-3`} aria-hidden="true">
      <div className={`${skeletonBarClass} w-2/3`} />
      <div className={`${skeletonBarClass} w-full`} />
      <div className={`${skeletonBarClass} w-5/6`} />
      <div className={`${skeletonBarClass} w-1/2`} />
    </div>
  )
}

function RequestCard({
  request,
  locale,
  pending,
  onClose,
}: {
  request: SendRequestResponse
  locale: string
  pending: boolean
  onClose: () => void
}) {
  const { t } = useTranslation()
  const closed = request.status === 'Closed'
  const canClose = !closed
  const route = t('sender.routeValue', {
    fromCity: request.fromCity,
    fromCountry: t(`sendRequest.countries.${request.fromCountry}`, { defaultValue: request.fromCountry }),
    toCity: request.toCity,
    toCountry: t(`sendRequest.countries.${request.toCountry}`, { defaultValue: request.toCountry }),
  })
  const hasDimensions =
    request.lengthCm !== null && request.widthCm !== null && request.heightCm !== null

  return (
    <article className={`${cardClass} flex flex-col gap-3`} aria-busy={pending}>
      <div className="flex flex-wrap items-start justify-between gap-2">
        <h2 className="min-w-0 flex-1 text-body font-semibold text-balance">{route}</h2>
        <span className={`${statusBadgeClass} ${statusTone(request.status)}`}>
          {t(`sender.status.${request.status}`)}
        </span>
      </div>
      <p className="text-body">
        <span className="text-label">{t('sender.deadline')}: </span>
        {formatTravelDate(request.deadline, locale)}
      </p>
      <p className="text-body">
        <span className="text-label">{t('sender.parcel')}: </span>
        {t(`sendRequest.parcel.${request.parcelType}`)}
      </p>
      <p className="text-body">
        <span className="text-label">{t('sender.weight')}: </span>
        {t('sender.weightValue', { weight: request.weightKg })}
      </p>
      {hasDimensions ? (
        <p className="text-body">
          <span className="text-label">{t('sender.dimensions')}: </span>
          {t('sender.dimensionsValue', {
            length: request.lengthCm,
            width: request.widthCm,
            height: request.heightCm,
          })}
        </p>
      ) : null}
      {request.notes ? (
        <p className="text-body">
          <span className="text-label">{t('sender.notes')}: </span>
          {request.notes}
        </p>
      ) : null}
      {closed ? <p className={quietTextClass}>{t('sender.closedNote')}</p> : null}
      <div className="flex flex-col gap-3 min-[600px]:flex-row">
        <Link
          to={`/sender/requests/${request.id}/matches`}
          className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
        >
          {t('sender.viewMatches')}
        </Link>
        {canClose ? (
          <button
            type="button"
            className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
            disabled={pending}
            onClick={onClose}
          >
            {t('sender.close')}
          </button>
        ) : null}
      </div>
    </article>
  )
}
