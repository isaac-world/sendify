import { useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { useUiStore } from '../stores/uiStore.ts'
import { themeChoices, type ThemeChoice } from '../theme/theme.ts'
import { iconButtonClass, menuItemClass, menuTriggerClass, popupClass } from '../ui/classes.ts'
import { useDismiss } from './useDismiss.ts'

function ThemeIcon() {
  return (
    <svg aria-hidden="true" viewBox="0 0 24 24" className="size-5 shrink-0" fill="none" stroke="currentColor" strokeWidth="1.75">
      <circle cx="12" cy="12" r="8" />
      <path d="M12 4a8 8 0 0 0 0 16Z" fill="currentColor" stroke="none" />
    </svg>
  )
}

type ThemeSwitcherProps = {
  showLabel?: boolean
}

export function ThemeSwitcher({ showLabel = false }: ThemeSwitcherProps) {
  const { t } = useTranslation()
  const theme = useUiStore((state) => state.theme)
  const setTheme = useUiStore((state) => state.setTheme)
  const rootRef = useRef<HTMLDivElement>(null)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const [open, setOpen] = useState(false)
  const listId = useId()
  const selectedIndex = Math.max(0, themeChoices.indexOf(theme))
  const [activeIndex, setActiveIndex] = useState(selectedIndex)
  const currentLabel = t(`theme.${theme}`)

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

  function select(choice: ThemeChoice) {
    setTheme(choice)
    close(true)
  }

  function move(next: number) {
    const count = themeChoices.length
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
        aria-label={t('theme.current', { theme: currentLabel })}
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
        <ThemeIcon />
        {showLabel ? <span>{currentLabel}</span> : null}
      </button>
      {open ? (
        <ul
          id={listId}
          role="listbox"
          aria-label={t('theme.label')}
          className={`${popupClass} end-0 w-48`}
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
              setActiveIndex(themeChoices.length - 1)
            }
          }}
        >
          {themeChoices.map((choice, index) => {
            const selected = choice === theme
            return (
              <li key={choice} role="presentation">
                <button
                  type="button"
                  role="option"
                  data-index={index}
                  aria-selected={selected}
                  tabIndex={index === activeIndex ? 0 : -1}
                  className={`${menuItemClass} justify-between`}
                  onClick={() => {
                    select(choice)
                  }}
                >
                  <span>{t(`theme.${choice}`)}</span>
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
