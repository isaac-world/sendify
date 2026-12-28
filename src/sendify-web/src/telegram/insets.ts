import { getTelegramMiniApp, type TelegramSafeAreaInset, type TelegramWebApp } from './webApp.ts'

const insetSides = ['top', 'right', 'bottom', 'left'] as const

function insetValue(inset: TelegramSafeAreaInset | undefined, side: (typeof insetSides)[number]): number {
  const value = inset?.[side]
  if (typeof value !== 'number' || !Number.isFinite(value) || value < 0) {
    return 0
  }
  return value
}

function cssPixels(value: number): string {
  return `${value}px`
}

function readCssPixel(root: HTMLElement, name: string): number {
  const raw = getComputedStyle(root).getPropertyValue(name).trim()
  if (!raw.endsWith('px')) {
    return 0
  }
  const value = Number.parseFloat(raw)
  return Number.isFinite(value) && value > 0 ? value : 0
}

export function resolveTelegramInsets(webApp: TelegramWebApp): TelegramSafeAreaInset {
  const root = document.documentElement
  return {
    top: Math.max(
      insetValue(webApp.safeAreaInset, 'top'),
      insetValue(webApp.contentSafeAreaInset, 'top'),
      readCssPixel(root, '--tg-safe-area-inset-top'),
      readCssPixel(root, '--tg-content-safe-area-inset-top'),
    ),
    right: Math.max(
      insetValue(webApp.safeAreaInset, 'right'),
      insetValue(webApp.contentSafeAreaInset, 'right'),
      readCssPixel(root, '--tg-safe-area-inset-right'),
      readCssPixel(root, '--tg-content-safe-area-inset-right'),
    ),
    bottom: Math.max(
      insetValue(webApp.safeAreaInset, 'bottom'),
      insetValue(webApp.contentSafeAreaInset, 'bottom'),
      readCssPixel(root, '--tg-safe-area-inset-bottom'),
      readCssPixel(root, '--tg-content-safe-area-inset-bottom'),
    ),
    left: Math.max(
      insetValue(webApp.safeAreaInset, 'left'),
      insetValue(webApp.contentSafeAreaInset, 'left'),
      readCssPixel(root, '--tg-safe-area-inset-left'),
      readCssPixel(root, '--tg-content-safe-area-inset-left'),
    ),
  }
}

export function resolveTelegramViewportHeight(webApp: TelegramWebApp): number | null {
  const stable = webApp.viewportStableHeight
  if (typeof stable === 'number' && Number.isFinite(stable) && stable > 0) {
    return stable
  }

  const live = webApp.viewportHeight
  if (typeof live === 'number' && Number.isFinite(live) && live > 0) {
    return live
  }

  const fromCss = readCssPixel(document.documentElement, '--tg-viewport-stable-height')
  return fromCss > 0 ? fromCss : null
}

export function applyTelegramViewportInsets(webApp: TelegramWebApp | null = getTelegramMiniApp()): void {
  if (!webApp) {
    return
  }

  const root = document.documentElement
  const insets = resolveTelegramInsets(webApp)
  root.style.setProperty('--sf-safe-area-top', cssPixels(insets.top))
  root.style.setProperty('--sf-safe-area-right', cssPixels(insets.right))
  root.style.setProperty('--sf-safe-area-bottom', cssPixels(insets.bottom))
  root.style.setProperty('--sf-safe-area-left', cssPixels(insets.left))

  const height = resolveTelegramViewportHeight(webApp)
  if (height !== null) {
    root.style.setProperty('--sf-viewport-stable-height', cssPixels(height))
  }
}

export function clearTelegramViewportInsets(): void {
  const root = document.documentElement
  root.style.removeProperty('--sf-safe-area-top')
  root.style.removeProperty('--sf-safe-area-right')
  root.style.removeProperty('--sf-safe-area-bottom')
  root.style.removeProperty('--sf-safe-area-left')
  root.style.removeProperty('--sf-viewport-stable-height')
}

export function watchTelegramViewport(onChange: () => void): () => void {
  const webApp = getTelegramMiniApp()
  if (!webApp || typeof webApp.onEvent !== 'function' || typeof webApp.offEvent !== 'function') {
    return () => {}
  }

  const events = ['viewportChanged', 'safeAreaChanged', 'contentSafeAreaChanged'] as const
  for (const event of events) {
    webApp.onEvent(event, onChange)
  }

  return () => {
    for (const event of events) {
      webApp.offEvent(event, onChange)
    }
  }
}
