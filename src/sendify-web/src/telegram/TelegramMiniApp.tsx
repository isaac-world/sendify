import { useEffect } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'

import { useAuthStore } from '../stores/authStore.ts'
import { bootTelegramMiniApp } from './boot.ts'
import { applyTelegramViewportInsets, watchTelegramViewport } from './insets.ts'
import { getTelegramMiniApp } from './webApp.ts'

const rootPath = '/'

export function TelegramMiniApp() {
  const navigate = useNavigate()
  const location = useLocation()
  const status = useAuthStore((state) => state.status)
  const telegramLinkPending = useAuthStore((state) => state.telegramLinkPending)
  const telegramBridgeError = useAuthStore((state) => state.telegramBridgeError)

  useEffect(() => {
    bootTelegramMiniApp()
    if (!getTelegramMiniApp()) {
      return undefined
    }

    const syncInsets = () => {
      applyTelegramViewportInsets()
    }
    syncInsets()
    return watchTelegramViewport(syncInsets)
  }, [])

  useEffect(() => {
    const webApp = getTelegramMiniApp()
    const backButton = webApp?.BackButton
    if (!backButton || typeof backButton.onClick !== 'function' || typeof backButton.offClick !== 'function') {
      return undefined
    }

    const onBack = () => {
      navigate(-1)
    }

    backButton.onClick(onBack)
    if (location.pathname === rootPath) {
      backButton.hide()
    } else {
      backButton.show()
    }

    return () => {
      backButton.offClick(onBack)
    }
  }, [location.pathname, navigate])

  useEffect(() => {
    if (!getTelegramMiniApp() || status !== 'anonymous') {
      return
    }

    if ((telegramLinkPending || telegramBridgeError) && !location.pathname.startsWith('/login')) {
      navigate('/login', { replace: true })
    }
  }, [location.pathname, navigate, status, telegramBridgeError, telegramLinkPending])

  useEffect(() => {
    return () => {
      getTelegramMiniApp()?.BackButton.hide()
    }
  }, [])

  return null
}
