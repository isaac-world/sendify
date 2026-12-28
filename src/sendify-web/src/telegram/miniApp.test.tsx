import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import { AppRoutes } from '../App.tsx'
import i18n from '../i18n/index.ts'
import { useAuthStore } from '../stores/authStore.ts'
import { useUiStore } from '../stores/uiStore.ts'
import {
  installTelegramMock,
  resetTelegramMockCounters,
  telegramExpandCalls,
  telegramReadyCalls,
  uninstallTelegramMock,
} from '../test/telegramMock.ts'
import { themeStorageKey } from '../theme/theme.ts'
import { bootTelegramMiniApp } from './boot.ts'
import { getTelegramMiniApp, isTelegramMiniApp, readTelegramWebApp } from './webApp.ts'

function renderMiniApp(path: string, history?: string[]) {
  const client = new QueryClient({
    defaultOptions: {
      queries: { retry: false },
      mutations: { retry: false },
    },
  })
  const entries = history ?? [path]
  const initialIndex = entries.length - 1

  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={entries} initialIndex={initialIndex}>
        <AppRoutes />
      </MemoryRouter>
    </QueryClientProvider>,
  )
}

beforeEach(async () => {
  localStorage.setItem('sendify.locale', 'en')
  localStorage.removeItem(themeStorageKey)
  document.documentElement.className = ''
  document.documentElement.style.colorScheme = ''
  delete document.documentElement.dataset.theme
  useUiStore.setState({ theme: 'system' })
  useAuthStore.setState({
    status: 'anonymous',
    session: null,
    pendingOtp: null,
    telegramLinkPending: false,
    telegramBridgeError: null,
  })
  resetTelegramMockCounters()
  uninstallTelegramMock()
  await i18n.changeLanguage('en')
})

afterEach(() => {
  uninstallTelegramMock()
})

describe('Telegram Mini App adapter', () => {
  it('leaves a standalone browser without a Telegram object unchanged', () => {
    expect(readTelegramWebApp()).toBeNull()
    expect(isTelegramMiniApp()).toBe(false)
    expect(getTelegramMiniApp()).toBeNull()
    expect(bootTelegramMiniApp()).toBe(false)
    expect(telegramReadyCalls()).toBe(0)
    expect(telegramExpandCalls()).toBe(0)
    expect(document.documentElement.classList.contains('telegram-mini-app')).toBe(false)
  })

  it('ignores a Telegram script object that is not running inside Telegram', () => {
    installTelegramMock({ initData: '', platform: 'unknown' })

    expect(readTelegramWebApp()).not.toBeNull()
    expect(isTelegramMiniApp()).toBe(false)
    expect(bootTelegramMiniApp()).toBe(false)
    expect(telegramReadyCalls()).toBe(0)
  })

  it('calls ready and expand when the Mini App boots', () => {
    installTelegramMock()

    expect(bootTelegramMiniApp()).toBe(true)
    expect(telegramReadyCalls()).toBe(1)
    expect(telegramExpandCalls()).toBe(1)
    expect(document.documentElement.classList.contains('telegram-mini-app')).toBe(true)
  })
})

describe('Telegram Mini App shell', () => {
  it('boots, expands, and writes safe-area CSS variables inside Telegram', async () => {
    installTelegramMock({
      viewportStableHeight: 712,
      safeAreaInset: { top: 12, right: 0, bottom: 20, left: 0 },
      contentSafeAreaInset: { top: 48, right: 8, bottom: 16, left: 4 },
    })

    renderMiniApp('/')

    expect(await screen.findByRole('heading', { name: 'Send a parcel with someone who is already traveling.' })).toBeInTheDocument()
    expect(telegramReadyCalls()).toBeGreaterThan(0)
    expect(telegramExpandCalls()).toBeGreaterThan(0)
    expect(document.documentElement.style.getPropertyValue('--sf-safe-area-top')).toBe('48px')
    expect(document.documentElement.style.getPropertyValue('--sf-safe-area-right')).toBe('8px')
    expect(document.documentElement.style.getPropertyValue('--sf-safe-area-bottom')).toBe('20px')
    expect(document.documentElement.style.getPropertyValue('--sf-safe-area-left')).toBe('4px')
    expect(document.documentElement.style.getPropertyValue('--sf-viewport-stable-height')).toBe('712px')
  })

  it('updates safe-area CSS variables when Telegram reports a viewport change', async () => {
    const telegram = installTelegramMock({
      viewportStableHeight: 640,
      contentSafeAreaInset: { top: 24, right: 0, bottom: 12, left: 0 },
    })
    renderMiniApp('/')
    expect(await screen.findByRole('button', { name: 'Theme: System' })).toBeInTheDocument()

    act(() => {
      telegram.setInsets(
        { top: 10, right: 0, bottom: 10, left: 0 },
        { top: 56, right: 0, bottom: 28, left: 0 },
      )
      telegram.setViewport(700)
      telegram.emit('viewportChanged')
      telegram.emit('contentSafeAreaChanged')
    })

    expect(document.documentElement.style.getPropertyValue('--sf-safe-area-top')).toBe('56px')
    expect(document.documentElement.style.getPropertyValue('--sf-safe-area-bottom')).toBe('28px')
    expect(document.documentElement.style.getPropertyValue('--sf-viewport-stable-height')).toBe('700px')
  })

  it('follows Telegram colorScheme when the saved theme is system', async () => {
    installTelegramMock({ colorScheme: 'dark' })
    renderMiniApp('/')

    expect(await screen.findByRole('button', { name: 'Theme: System' })).toBeInTheDocument()
    expect(document.documentElement).toHaveClass('dark')
    expect(document.documentElement.dataset.theme).toBe('system')
    expect(document.documentElement.style.colorScheme).toBe('dark')
  })

  it('updates the system theme when Telegram fires themeChanged', async () => {
    const telegram = installTelegramMock({ colorScheme: 'light' })
    renderMiniApp('/')
    expect(await screen.findByRole('button', { name: 'Theme: System' })).toBeInTheDocument()
    expect(document.documentElement).not.toHaveClass('dark')

    act(() => {
      telegram.setColorScheme('dark')
      telegram.emit('themeChanged')
    })

    expect(document.documentElement).toHaveClass('dark')
    expect(document.documentElement.style.colorScheme).toBe('dark')
  })

  it('keeps an explicit light choice when Telegram is dark', async () => {
    const user = userEvent.setup()
    const telegram = installTelegramMock({ colorScheme: 'dark' })
    renderMiniApp('/')

    await user.click(await screen.findByRole('button', { name: 'Theme: System' }))
    await user.click(screen.getByRole('option', { name: 'Light' }))

    expect(localStorage.getItem(themeStorageKey)).toBe('light')
    expect(document.documentElement).not.toHaveClass('dark')
    expect(document.documentElement.style.colorScheme).toBe('light')

    act(() => {
      telegram.setColorScheme('dark')
      telegram.emit('themeChanged')
    })

    expect(document.documentElement).not.toHaveClass('dark')
    expect(document.documentElement.dataset.theme).toBe('light')
  })

  it('keeps an explicit dark choice when Telegram is light', async () => {
    localStorage.setItem(themeStorageKey, 'dark')
    useUiStore.setState({ theme: 'dark' })
    const telegram = installTelegramMock({ colorScheme: 'light' })
    renderMiniApp('/')

    expect(await screen.findByRole('button', { name: 'Theme: Dark' })).toBeInTheDocument()
    expect(document.documentElement).toHaveClass('dark')

    act(() => {
      telegram.setColorScheme('light')
      telegram.emit('themeChanged')
    })

    expect(document.documentElement).toHaveClass('dark')
    expect(document.documentElement.dataset.theme).toBe('dark')
  })

  it('hides the Telegram BackButton on the root route and shows it elsewhere', async () => {
    const telegram = installTelegramMock()
    const home = renderMiniApp('/')
    expect(await screen.findByRole('heading', { name: 'Send a parcel with someone who is already traveling.' })).toBeInTheDocument()
    expect(telegram.BackButton.isVisible).toBe(false)
    home.unmount()

    renderMiniApp('/about')
    expect(await screen.findByRole('heading', { name: 'One account, two roles' })).toBeInTheDocument()
    expect(telegram.BackButton.isVisible).toBe(true)
  })

  it('sends Telegram BackButton clicks through React Router', async () => {
    const telegram = installTelegramMock()
    renderMiniApp('/about', ['/', '/about'])
    expect(await screen.findByRole('heading', { name: 'One account, two roles' })).toBeInTheDocument()
    expect(telegram.BackButton.isVisible).toBe(true)

    act(() => {
      telegram.clickBack()
    })

    expect(await screen.findByRole('heading', { name: 'Send a parcel with someone who is already traveling.' })).toBeInTheDocument()
    expect(telegram.BackButton.isVisible).toBe(false)
  })

  it('removes the BackButton listener on unmount', async () => {
    const telegram = installTelegramMock()
    const view = renderMiniApp('/about')
    expect(await screen.findByRole('heading', { name: 'One account, two roles' })).toBeInTheDocument()

    view.unmount()
    expect(telegram.BackButton.isVisible).toBe(false)

    act(() => {
      telegram.clickBack()
    })
    expect(screen.queryByRole('heading', { name: 'One account, two roles' })).not.toBeInTheDocument()
  })

  it('does not call Telegram APIs in a standalone browser render', async () => {
    renderMiniApp('/about')

    expect(await screen.findByRole('heading', { name: 'One account, two roles' })).toBeInTheDocument()
    expect(telegramReadyCalls()).toBe(0)
    expect(telegramExpandCalls()).toBe(0)
    expect(document.documentElement.style.getPropertyValue('--sf-safe-area-top')).toBe('')
    expect(document.documentElement.classList.contains('telegram-mini-app')).toBe(false)
  })
})
