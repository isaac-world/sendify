import { useMutation } from '@tanstack/react-query'
import type { TFunction } from 'i18next'
import { useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { createContactEvent } from '../api/endpoints.ts'
import { isApiRequestError } from '../api/errors.ts'
import type { ContactChannel, ContactEventResponse, TripResponse } from '../api/types.ts'
import { translateApiError } from '../i18n/translateError.ts'
import { useMinWidth } from '../layout/useMinWidth.ts'
import {
  dialogPanelClass,
  overlayScrimClass,
  secondaryButtonClass,
  sheetPanelClass,
} from '../ui/classes.ts'
import { ContactChannelIcon } from './ContactChannelIcons.tsx'
import { isAllowedContactDeeplink, openContactDeeplink } from './deeplink.ts'

const desktopMinWidth = 600
const channelOrder: ContactChannel[] = ['Sms', 'Call', 'WhatsApp', 'Telegram', 'Email']

type ContactChannelSheetProps = {
  open: boolean
  trip: TripResponse | null
  sendRequestId: string
  onDismiss: () => void
}

function offeredChannels(trip: TripResponse | null): ContactChannel[] {
  if (!trip) {
    return []
  }

  const offered = new Set(trip.contactChannels)
  return channelOrder.filter((channel) => offered.has(channel))
}

function contactErrorMessage(error: unknown, t: TFunction, online: boolean): string {
  if (!online) {
    return t('contact.offline')
  }
  if (!isApiRequestError(error) || error.code === 'network') {
    return t('contact.network')
  }
  return translateApiError(error, t)
}

export function ContactChannelSheet({
  open,
  trip,
  sendRequestId,
  onDismiss,
}: ContactChannelSheetProps) {
  const { t } = useTranslation()
  const wide = useMinWidth(desktopMinWidth)
  const titleId = useId()
  const bodyId = useId()
  const panelRef = useRef<HTMLDivElement>(null)
  const firstChannelRef = useRef<HTMLButtonElement>(null)
  const previousFocus = useRef<HTMLElement | null>(null)
  const [pendingChannel, setPendingChannel] = useState<ContactChannel | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [opened, setOpened] = useState<ContactEventResponse | null>(null)

  const contactMutation = useMutation({
    mutationFn: (body: { tripId: string; sendRequestId: string; channel: ContactChannel }) =>
      createContactEvent(body),
  })

  const pending = contactMutation.isPending
  const channels = offeredChannels(trip)

  useEffect(() => {
    if (!open) {
      return undefined
    }

    previousFocus.current = document.activeElement instanceof HTMLElement ? document.activeElement : null
    firstChannelRef.current?.focus()

    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape' && !pending) {
        event.preventDefault()
        onDismiss()
        return
      }

      if (event.key !== 'Tab' || !panelRef.current) {
        return
      }

      const focusable = [
        ...panelRef.current.querySelectorAll<HTMLElement>('button:not([disabled]), a[href]'),
      ]
      if (focusable.length === 0) {
        return
      }

      const first = focusable[0]
      const last = focusable[focusable.length - 1]
      if (!first || !last) {
        return
      }

      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault()
        last.focus()
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault()
        first.focus()
      }
    }

    document.addEventListener('keydown', onKey)
    const originalOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    return () => {
      document.removeEventListener('keydown', onKey)
      document.body.style.overflow = originalOverflow
      previousFocus.current?.focus()
    }
  }, [open, pending, onDismiss])

  function chooseChannel(channel: ContactChannel) {
    if (!trip || pending) {
      return
    }

    if (!navigator.onLine) {
      setError(t('contact.offline'))
      return
    }

    setError(null)
    setOpened(null)
    setPendingChannel(channel)
    contactMutation.mutate(
      { tripId: trip.id, sendRequestId, channel },
      {
        onSuccess: (event) => {
          setPendingChannel(null)
          if (!isAllowedContactDeeplink(event.deeplink)) {
            setError(t('contact.invalidDeeplink'))
            return
          }
          setOpened(event)
          openContactDeeplink(event.deeplink)
        },
        onError: (reason) => {
          setPendingChannel(null)
          setError(contactErrorMessage(reason, t, navigator.onLine))
        },
      },
    )
  }

  if (!open || !trip) {
    return null
  }

  const presentation = wide ? 'dialog' : 'sheet'
  const openedChannel = opened?.channel
  const openedLabel =
    openedChannel && channelOrder.includes(openedChannel as ContactChannel)
      ? t(`tripPost.channel.${openedChannel}`)
      : openedChannel

  return (
    <div className={`flex ${wide ? 'items-center justify-center p-4' : 'items-end'} ${overlayScrimClass}`}>
      <button
        type="button"
        className="absolute inset-0 cursor-default"
        aria-label={t('contact.dismiss')}
        disabled={pending}
        onClick={() => {
          if (!pending) {
            onDismiss()
          }
        }}
      />
      <div
        ref={panelRef}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        aria-describedby={bodyId}
        data-presentation={presentation}
        className={`${wide ? `${dialogPanelClass} overlay-dialog` : `${sheetPanelClass} overlay-sheet`}`}
      >
        <h2 id={titleId} className="text-title text-balance">
          {t('contact.title')}
        </h2>
        <p id={bodyId} className="text-body">
          {t('contact.body')}
        </p>
        {error ? (
          <p role="alert" className="text-danger">
            {error}
          </p>
        ) : null}
        <ul className="flex flex-col gap-2" aria-label={t('contact.channelsLabel')}>
          {channels.map((channel, index) => {
            const label = t(`tripPost.channel.${channel}`)
            const busy = pendingChannel === channel
            return (
              <li key={channel}>
                <button
                  ref={index === 0 ? firstChannelRef : undefined}
                  type="button"
                  className={`${secondaryButtonClass} w-full justify-start gap-3 px-3`}
                  disabled={pending}
                  aria-busy={busy}
                  onClick={() => {
                    chooseChannel(channel)
                  }}
                >
                  <ContactChannelIcon channel={channel} />
                  <span>{busy ? t('contact.pending', { channel: label }) : label}</span>
                </button>
              </li>
            )
          })}
        </ul>
        {opened && openedLabel ? (
          <div className="flex flex-col gap-3">
            <p role="status" className="text-body">
              {t('contact.opened', { channel: openedLabel })}
            </p>
            <a
              href={opened.deeplink}
              className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
              rel="noopener noreferrer"
              target={opened.deeplink.startsWith('https:') ? '_blank' : undefined}
            >
              {t('contact.openChannel', { channel: openedLabel })}
            </a>
          </div>
        ) : null}
        <button
          type="button"
          className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
          disabled={pending}
          onClick={onDismiss}
        >
          {t('contact.close')}
        </button>
      </div>
    </div>
  )
}
