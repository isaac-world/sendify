import { useEffect, useId, useRef } from 'react'
import { useTranslation } from 'react-i18next'

import { useMinWidth } from '../../layout/useMinWidth.ts'
import {
  dialogPanelClass,
  overlayScrimClass,
  secondaryButtonClass,
  sheetPanelClass,
} from '../../ui/classes.ts'

const desktopMinWidth = 600

type CloseSendRequestConfirmProps = {
  open: boolean
  pending: boolean
  onConfirm: () => void
  onDismiss: () => void
}

export function CloseSendRequestConfirm({
  open,
  pending,
  onConfirm,
  onDismiss,
}: CloseSendRequestConfirmProps) {
  const { t } = useTranslation()
  const wide = useMinWidth(desktopMinWidth)
  const titleId = useId()
  const bodyId = useId()
  const panelRef = useRef<HTMLDivElement>(null)
  const keepRef = useRef<HTMLButtonElement>(null)
  const previousFocus = useRef<HTMLElement | null>(null)

  useEffect(() => {
    if (!open) {
      return undefined
    }

    previousFocus.current = document.activeElement instanceof HTMLElement ? document.activeElement : null
    keepRef.current?.focus()

    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape' && !pending) {
        event.preventDefault()
        onDismiss()
        return
      }

      if (event.key !== 'Tab' || !panelRef.current) {
        return
      }

      const focusable = [...panelRef.current.querySelectorAll<HTMLElement>('button:not([disabled])')]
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

  if (!open) {
    return null
  }

  const presentation = wide ? 'dialog' : 'sheet'

  return (
    <div className={`flex ${wide ? 'items-center justify-center p-4' : 'items-end'} ${overlayScrimClass}`}>
      <button
        type="button"
        className="absolute inset-0 cursor-default"
        aria-label={t('sender.closeDismiss')}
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
          {t('sender.closeTitle')}
        </h2>
        <p id={bodyId} className="text-body">
          {t('sender.closeBody')}
        </p>
        <div className="flex flex-col gap-3 min-[600px]:flex-row">
          <button
            type="button"
            className={`${secondaryButtonClass} w-full border-danger text-danger min-[600px]:w-fit`}
            disabled={pending}
            onClick={onConfirm}
          >
            {pending ? t('sender.closing') : t('sender.closeConfirm')}
          </button>
          <button
            ref={keepRef}
            type="button"
            className={`${secondaryButtonClass} w-full min-[600px]:w-fit`}
            disabled={pending}
            onClick={onDismiss}
          >
            {t('sender.closeKeep')}
          </button>
        </div>
      </div>
    </div>
  )
}
