export const focusRing =
  'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink focus-visible:ring-offset-2 focus-visible:ring-offset-paper'

export const navLinkClass = `rounded-sm text-ink no-underline ${focusRing} aria-[current=page]:text-accent aria-[current=page]:underline`

export const fieldClass = `min-h-11 w-full border border-line bg-paper ps-3 pe-3 text-ink ${focusRing}`

export const primaryButtonClass = `min-h-11 border border-accent bg-accent ps-4 pe-4 font-semibold text-accent-ink ${focusRing} disabled:cursor-not-allowed disabled:opacity-60`

export const secondaryButtonClass = `min-h-11 border border-line bg-paper ps-3 pe-3 text-ink ${focusRing} disabled:cursor-not-allowed disabled:opacity-60 aria-pressed:border-accent aria-pressed:bg-accent aria-pressed:text-accent-ink`
