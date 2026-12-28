export const focusRing =
  'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink focus-visible:ring-offset-2 focus-visible:ring-offset-paper'

export const navLinkClass = `inline-flex min-h-target items-center rounded-button px-3 text-label text-ink no-underline ${focusRing} aria-[current=page]:text-accent aria-[current=page]:underline`

export const fieldClass = `box-border h-target w-full rounded-field border border-line bg-paper px-3 text-body text-ink focus-visible:border-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-ink`

export const fieldShellClass = `box-border flex h-target w-full items-center gap-2 rounded-field border border-line bg-paper px-3 focus-within:border-ink focus-within:ring-2 focus-within:ring-inset focus-within:ring-ink`

export const primaryButtonClass = `inline-flex min-h-target items-center justify-center rounded-button border border-accent bg-accent px-5 text-label text-accent-ink no-underline ${focusRing} disabled:cursor-not-allowed disabled:opacity-60`

export const secondaryButtonClass = `inline-flex min-h-target items-center justify-center rounded-button border border-line bg-paper px-4 text-label text-ink no-underline ${focusRing} disabled:cursor-not-allowed disabled:opacity-60`

export const menuTriggerClass = `inline-flex h-target max-w-full shrink-0 items-center gap-2 rounded-button border border-line bg-paper px-3 text-label text-ink ${focusRing}`

export const iconButtonClass = `inline-flex size-target shrink-0 items-center justify-center rounded-button border border-line bg-paper text-ink ${focusRing}`

export const menuItemClass = `flex min-h-target w-full items-center rounded-field px-3 text-start text-body font-normal text-ink ${focusRing} hover:bg-line aria-selected:bg-line`

export const popupClass =
  'absolute z-30 mt-1 min-w-56 rounded-field border border-line bg-paper p-1 shadow-sm'

export const quietTextClass = 'text-[14px] font-normal leading-snug text-support'

export const cardClass = 'rounded-xl border border-line bg-surface-1 p-4 min-[600px]:p-6'

export const textareaClass = `box-border min-h-32 w-full rounded-field border border-line bg-paper px-3 py-3 text-body text-ink focus-visible:border-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-ink`

export const choiceRowClass = `flex min-h-target items-center gap-3 rounded-field px-1 text-body text-ink`

export const skeletonBarClass = 'h-4 rounded-sm bg-surface-2'

export const statusBadgeClass =
  'inline-flex min-h-8 items-center rounded-full border px-3 text-label'

export const overlayScrimClass = 'overlay-scrim fixed inset-0 z-40 bg-ink/40'

export const dialogPanelClass =
  'overlay-dialog-panel relative z-50 flex w-full max-w-lg flex-col gap-4 overflow-y-auto rounded-xl border border-line bg-surface-1 p-4 min-[600px]:p-6'

export const sheetPanelClass =
  'overlay-sheet-panel relative z-50 flex w-full flex-col gap-4 overflow-y-auto rounded-t-xl border border-line bg-surface-1 p-4'
