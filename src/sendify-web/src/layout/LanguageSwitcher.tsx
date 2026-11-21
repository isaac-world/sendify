import { useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { localeChoices } from '../locales.ts'
import { useUiStore } from '../stores/uiStore.ts'
import { iconButtonClass, menuItemClass, menuTriggerClass, popupClass } from '../ui/classes.ts'
import { useDismiss } from './useDismiss.ts'

function GlobeIcon() {
  return (
    <svg aria-hidden="true" viewBox="0 0 24 24" className="size-5 shrink-0" fill="none" stroke="currentColor" strokeWidth="1.75">
      <circle cx="12" cy="12" r="9" />
      <path d="M3 12h18" />
      <path d="M12 3c2.6 2.7 3.9 5.8 3.9 9s-1.3 6.3-3.9 9c-2.6-2.7-3.9-5.8-3.9-9s1.3-6.3 3.9-9Z" />
    </svg>
  )
}

type LanguageSwitcherProps = {
  showLabel?: boolean
}

export function LanguageSwitcher({ showLabel = true }: LanguageSwitcherProps) {
  const { t } = useTranslation()
  const locale = useUiStore((state) => state.locale)
  const setLocale = useUiStore((state) => state.setLocale)
  const rootRef = useRef<HTMLDivElement>(null)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const [open, setOpen] = useState(false)
  const listId = useId()
  const selectedIndex = Math.max(
    0,
    localeChoices.findIndex((item) => locale === item.code || locale.startsWith(`${item.code}-`)),
  )
  const current = localeChoices[selectedIndex] ?? localeChoices[0]
  const [activeIndex, setActiveIndex] = useState(selectedIndex)

  function close(restoreFocus: boolean) {
    setOpen(false)
    if (restoreFocus) {
      triggerRef.current?.focus()
    }
  }

  useDismiss(open, rootRef, () => {
    close(true)
  })

  useEffect(() => {
    if (!open) {
      return
    }
    rootRef.current?.querySelector<HTMLElement>(`[data-index="${activeIndex}"]`)?.focus()
  }, [open, activeIndex])

  function select(code: string) {
    setLocale(code)
    close(true)
  }

  function move(next: number) {
    const count = localeChoices.length
    setActiveIndex((next + count) % count)
  }

  return (
    <div ref={rootRef} className="relative">
      <button
        ref={triggerRef}
        type="button"
        className={showLabel ? menuTriggerClass : iconButtonClass}
        aria-haspopup="listbox"
        aria-expanded={open}
        aria-controls={listId}
        aria-label={t('locale.current', { language: current.endonym })}
        onClick={() => {
          setActiveIndex(selectedIndex)
          setOpen((value) => !value)
        }}
        onKeyDown={(event) => {
          if (open) {
            return
          }
          if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault()
            setActiveIndex(selectedIndex)
            setOpen(true)
          }
        }}
      >
        <GlobeIcon />
        {showLabel ? <span className="max-w-[7rem] truncate min-[840px]:max-w-none">{current.endonym}</span> : null}
      </button>
      {open ? (
        <ul
          id={listId}
          role="listbox"
          aria-label={t('locale.label')}
          className={`${popupClass} end-0 max-h-[70svh] w-56 overflow-auto`}
          onKeyDown={(event) => {
            if (event.key === 'ArrowDown') {
              event.preventDefault()
              move(activeIndex + 1)
            } else if (event.key === 'ArrowUp') {
              event.preventDefault()
              move(activeIndex - 1)
            } else if (event.key === 'Home') {
              event.preventDefault()
              setActiveIndex(0)
            } else if (event.key === 'End') {
              event.preventDefault()
              setActiveIndex(localeChoices.length - 1)
            }
          }}
        >
          {localeChoices.map((item, index) => {
            const selected = index === selectedIndex
            return (
              <li key={item.code} role="presentation">
                <button
                  type="button"
                  role="option"
                  data-index={index}
                  aria-selected={selected}
                  tabIndex={index === activeIndex ? 0 : -1}
                  className={`${menuItemClass} justify-between`}
                  onClick={() => {
                    select(item.code)
                  }}
                >
                  <span>{item.endonym}</span>
                  {selected ? (
                    <span aria-hidden="true">✓</span>
                  ) : null}
                </button>
              </li>
            )
          })}
        </ul>
      ) : null}
    </div>
  )
}
