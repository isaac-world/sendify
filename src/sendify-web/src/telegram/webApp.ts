export type TelegramColorScheme = 'light' | 'dark'

export type TelegramSafeAreaInset = {
  top: number
  bottom: number
  left: number
  right: number
}

export type TelegramBackButton = {
  isVisible: boolean
  show: () => void
  hide: () => void
  onClick: (callback: () => void) => void
  offClick: (callback: () => void) => void
}

export type TelegramWebAppEvent =
  | 'themeChanged'
  | 'viewportChanged'
  | 'safeAreaChanged'
  | 'contentSafeAreaChanged'

export type TelegramWebApp = {
  ready: () => void
  expand: () => void
  colorScheme: TelegramColorScheme
  viewportHeight: number
  viewportStableHeight: number
  safeAreaInset?: TelegramSafeAreaInset
  contentSafeAreaInset?: TelegramSafeAreaInset
  platform?: string
  initData?: string
  BackButton: TelegramBackButton
  onEvent: (event: TelegramWebAppEvent | string, callback: () => void) => void
  offEvent: (event: TelegramWebAppEvent | string, callback: () => void) => void
}

type TelegramWindow = Window & {
  Telegram?: {
    WebApp?: TelegramWebApp
  }
}

const telegramPlatforms = new Set(['android', 'android_x', 'ios', 'macos', 'tdesktop', 'weba', 'webk', 'unigram'])

function asTelegramWindow(): TelegramWindow | null {
  if (typeof window === 'undefined') {
    return null
  }
  return window
}

export function readTelegramWebApp(): TelegramWebApp | null {
  const host = asTelegramWindow()
  const webApp = host?.Telegram?.WebApp
  if (!webApp || typeof webApp.ready !== 'function' || typeof webApp.expand !== 'function') {
    return null
  }
  return webApp
}

export function isTelegramMiniApp(webApp: TelegramWebApp | null = readTelegramWebApp()): webApp is TelegramWebApp {
  if (!webApp) {
    return false
  }

  if (typeof webApp.initData === 'string' && webApp.initData.length > 0) {
    return true
  }

  return typeof webApp.platform === 'string' && telegramPlatforms.has(webApp.platform)
}

export function getTelegramMiniApp(): TelegramWebApp | null {
  const webApp = readTelegramWebApp()
  return isTelegramMiniApp(webApp) ? webApp : null
}

export function readTelegramColorScheme(): TelegramColorScheme | null {
  const webApp = getTelegramMiniApp()
  if (!webApp) {
    return null
  }
  return webApp.colorScheme === 'dark' ? 'dark' : 'light'
}

export function watchTelegramColorScheme(onChange: () => void): () => void {
  const webApp = getTelegramMiniApp()
  if (!webApp || typeof webApp.onEvent !== 'function' || typeof webApp.offEvent !== 'function') {
    return () => {}
  }

  webApp.onEvent('themeChanged', onChange)
  return () => {
    webApp.offEvent('themeChanged', onChange)
  }
}
