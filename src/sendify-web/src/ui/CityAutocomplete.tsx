import { useId, useMemo, useRef, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'

import { useDismiss } from '../layout/useDismiss.ts'
import { suggestCities } from '../trips/cities.ts'
import { fieldClass, menuItemClass, popupClass } from './classes.ts'

type CityAutocompleteProps = {
  id: string
  label: string
  value: string
  error?: string
  hintId?: string
  disabled?: boolean
  onChange: (value: string) => void
}

export function CityAutocomplete({
  id,
  label,
  value,
  error,
  hintId,
  disabled = false,
  onChange,
}: CityAutocompleteProps) {
  const { t } = useTranslation()
  const listId = useId()
  const rootRef = useRef<HTMLDivElement>(null)
  const [open, setOpen] = useState(false)
  const [activeIndex, setActiveIndex] = useState(0)
  const suggestions = useMemo(() => suggestCities(value), [value])
  const errorId = `${id}-error`

  useDismiss(open, rootRef, () => {
    setOpen(false)
  })

  function choose(canonical: string) {
    onChange(canonical)
    setOpen(false)
  }

  function onKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === 'ArrowDown') {
      event.preventDefault()
      setOpen(true)
      setActiveIndex((index) => (suggestions.length === 0 ? 0 : (index + 1) % suggestions.length))
      return
    }

    if (event.key === 'ArrowUp') {
      event.preventDefault()
      setOpen(true)
      setActiveIndex((index) =>
        suggestions.length === 0 ? 0 : (index - 1 + suggestions.length) % suggestions.length,
      )
      return
    }

    if (event.key === 'Enter' && open && suggestions[activeIndex]) {
      event.preventDefault()
      choose(suggestions[activeIndex].canonical)
      return
    }

    if (event.key === 'Escape' && open) {
      event.preventDefault()
      setOpen(false)
    }
  }

  const describedBy = [hintId, error ? errorId : null].filter(Boolean).join(' ') || undefined
  const active = suggestions[activeIndex]

  return (
    <div ref={rootRef} className="relative flex flex-col gap-1">
      <label htmlFor={id} className="text-label">
        {label}
      </label>
      <input
        id={id}
        role="combobox"
        aria-autocomplete="list"
        aria-expanded={open}
        aria-controls={listId}
        aria-activedescendant={open && active ? `${id}-option-${activeIndex}` : undefined}
        autoComplete="off"
        autoCapitalize="words"
        className={fieldClass}
        value={value}
        disabled={disabled}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        onChange={(event) => {
          onChange(event.target.value)
          setActiveIndex(0)
          setOpen(true)
        }}
        onKeyDown={onKeyDown}
        onBlur={(event) => {
          const next = event.relatedTarget
          if (!(next instanceof Node) || !rootRef.current?.contains(next)) {
            setOpen(false)
          }
        }}
      />
      {open && !disabled ? (
        <ul id={listId} role="listbox" aria-label={t('tripPost.citySuggestions')} className={`${popupClass} start-0 end-0 max-h-64 overflow-auto`}>
          {suggestions.length === 0 ? (
            <li className="px-3 py-2 text-body text-support">{t('tripPost.cityNoSuggestions')}</li>
          ) : (
            suggestions.map((suggestion, index) => {
              const selected = index === activeIndex
              const optionLabel = suggestion.matchedAlias
                ? t('tripPost.cityAliasOption', {
                    city: suggestion.canonical,
                    alias: suggestion.matchedAlias,
                  })
                : suggestion.canonical

              return (
                <li key={suggestion.canonical} role="presentation">
                  <button
                    type="button"
                    id={`${id}-option-${index}`}
                    role="option"
                    aria-selected={selected}
                    className={menuItemClass}
                    onMouseDown={(event) => {
                      event.preventDefault()
                    }}
                    onClick={() => {
                      choose(suggestion.canonical)
                    }}
                  >
                    {optionLabel}
                  </button>
                </li>
              )
            })
          )}
        </ul>
      ) : null}
      {error ? (
        <p id={errorId} className="text-danger">
          {error}
        </p>
      ) : null}
    </div>
  )
}
