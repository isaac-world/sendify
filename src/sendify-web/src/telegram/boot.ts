import { applyTelegramViewportInsets } from './insets.ts'
import { getTelegramMiniApp } from './webApp.ts'

export function bootTelegramMiniApp(): boolean {
  const webApp = getTelegramMiniApp()
  if (!webApp) {
    return false
  }

  document.documentElement.classList.add('telegram-mini-app')
  webApp.ready()
  webApp.expand()
  applyTelegramViewportInsets(webApp)
  return true
}
