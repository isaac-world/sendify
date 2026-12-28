import type { TelegramColorScheme, TelegramSafeAreaInset, TelegramWebApp } from '../telegram/webApp.ts'

export type TelegramMock = TelegramWebApp & {
  emit: (event: string) => void
  clickBack: () => void
  setColorScheme: (scheme: TelegramColorScheme) => void
  setInsets: (safe: TelegramSafeAreaInset, content?: TelegramSafeAreaInset) => void
  setViewport: (stableHeight: number, height?: number) => void
}

const zeroInset: TelegramSafeAreaInset = { top: 0, right: 0, bottom: 0, left: 0 }

export function installTelegramMock(options?: {
  colorScheme?: TelegramColorScheme
  initData?: string
  platform?: string
  viewportStableHeight?: number
  safeAreaInset?: TelegramSafeAreaInset
  contentSafeAreaInset?: TelegramSafeAreaInset
}): TelegramMock {
  const listeners = new Map<string, Set<() => void>>()
  const backListeners = new Set<() => void>()

  const mock: TelegramMock = {
    ready: () => {},
    expand: () => {},
    colorScheme: options?.colorScheme ?? 'light',
    viewportHeight: options?.viewportStableHeight ?? 640,
    viewportStableHeight: options?.viewportStableHeight ?? 640,
    safeAreaInset: options?.safeAreaInset ?? { ...zeroInset },
    contentSafeAreaInset: options?.contentSafeAreaInset ?? { ...zeroInset },
    platform: options?.platform ?? 'tdesktop',
    initData: options?.initData ?? 'query_id=test',
    BackButton: {
      isVisible: false,
      show() {
        mock.BackButton.isVisible = true
      },
      hide() {
        mock.BackButton.isVisible = false
      },
      onClick(callback) {
        backListeners.add(callback)
      },
      offClick(callback) {
        backListeners.delete(callback)
      },
    },
    onEvent(event, callback) {
      const bucket = listeners.get(event) ?? new Set()
      bucket.add(callback)
      listeners.set(event, bucket)
    },
    offEvent(event, callback) {
      listeners.get(event)?.delete(callback)
    },
    emit(event) {
      for (const listener of listeners.get(event) ?? []) {
        listener()
      }
    },
    clickBack() {
      for (const listener of backListeners) {
        listener()
      }
    },
    setColorScheme(scheme) {
      mock.colorScheme = scheme
    },
    setInsets(safe, content = safe) {
      mock.safeAreaInset = { ...safe }
      mock.contentSafeAreaInset = { ...content }
    },
    setViewport(stableHeight, height = stableHeight) {
      mock.viewportStableHeight = stableHeight
      mock.viewportHeight = height
    },
  }

  mock.ready = () => {
    readyCalls += 1
  }
  mock.expand = () => {
    expandCalls += 1
  }

  window.Telegram = { WebApp: mock }
  return mock
}

let readyCalls = 0
let expandCalls = 0

export function telegramReadyCalls(): number {
  return readyCalls
}

export function telegramExpandCalls(): number {
  return expandCalls
}

export function resetTelegramMockCounters(): void {
  readyCalls = 0
  expandCalls = 0
}

export function uninstallTelegramMock(): void {
  Reflect.deleteProperty(window, 'Telegram')
  document.documentElement.classList.remove('telegram-mini-app')
  document.documentElement.style.removeProperty('--sf-safe-area-top')
  document.documentElement.style.removeProperty('--sf-safe-area-right')
  document.documentElement.style.removeProperty('--sf-safe-area-bottom')
  document.documentElement.style.removeProperty('--sf-safe-area-left')
  document.documentElement.style.removeProperty('--sf-viewport-stable-height')
}

declare global {
  interface Window {
    Telegram?: {
      WebApp?: TelegramWebApp
    }
  }
}
