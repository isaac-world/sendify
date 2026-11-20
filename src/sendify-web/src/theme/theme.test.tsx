import { act, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import i18n from '../i18n/index.ts'
import { useAuthStore } from '../stores/authStore.ts'
import { useUiStore } from '../stores/uiStore.ts'
import { renderApp } from '../test/renderApp.tsx'
import pageHtml from '../../index.html?raw'
import { readStoredTheme, resolveColorScheme, themeStorageKey } from './theme.ts'

let restoreMedia: (() => void) | undefined

function installMatchMedia(initial: { dark: boolean; wide?: boolean }) {
  let dark = initial.dark
  const wide = initial.wide ?? true
  const listeners = new Set<() => void>()
  const original = window.matchMedia

  window.matchMedia = ((query: string) => {
    const matches = query.includes('prefers-color-scheme') ? dark : query.includes('min-width') ? wide : false
    return {
      matches,
      media: query,
      onchange: null,
      addListener: () => {},
      removeListener: () => {},
      addEventListener: (type: string, listener: EventListener) => {
        if (type === 'change' && query.includes('prefers-color-scheme')) {
          listeners.add(listener as () => void)
        }
      },
      removeEventListener: (type: string, listener: EventListener) => {
        if (type === 'change') {
          listeners.delete(listener as () => void)
        }
      },
      dispatchEvent: () => true,
    }
  }) as unknown as typeof window.matchMedia

  restoreMedia = () => {
    if (original) {
      window.matchMedia = original
    } else {
      Reflect.deleteProperty(window, 'matchMedia')
    }
  }

  return {
    setDark(next: boolean) {
      dark = next
      for (const listener of listeners) {
        listener()
      }
    },
  }
}

beforeEach(async () => {
  localStorage.setItem('sendify.locale', 'en')
  localStorage.removeItem(themeStorageKey)
  document.documentElement.className = ''
  document.documentElement.style.colorScheme = ''
  delete document.documentElement.dataset.theme
  useUiStore.setState({ theme: 'system' })
  useAuthStore.setState({ status: 'anonymous', session: null, pendingOtp: null })
  await i18n.changeLanguage('en')
})

afterEach(() => {
  restoreMedia?.()
  restoreMedia = undefined
})

describe('theme choice', () => {
  it('uses the system scheme when nothing is saved', () => {
    expect(readStoredTheme()).toBe('system')
    expect(resolveColorScheme('system', true)).toBe('dark')
    expect(resolveColorScheme('system', false)).toBe('light')
  })

  it('ignores a stored value that is not a theme choice', () => {
    localStorage.setItem(themeStorageKey, 'blue')
    expect(readStoredTheme()).toBe('system')
  })

  it('follows a dark system setting until the person chooses', async () => {
    installMatchMedia({ dark: true })
    renderApp('/')

    expect(await screen.findByRole('heading', { name: 'Send a parcel with someone who is already traveling.' })).toBeInTheDocument()
    expect(document.documentElement).toHaveClass('dark')
    expect(document.documentElement.dataset.theme).toBe('system')
    expect(document.documentElement.style.colorScheme).toBe('dark')
  })

  it('follows a light system setting when that is the system choice', async () => {
    installMatchMedia({ dark: false })
    renderApp('/')

    expect(await screen.findByRole('button', { name: 'Theme: System' })).toBeInTheDocument()
    expect(document.documentElement).not.toHaveClass('dark')
    expect(document.documentElement.style.colorScheme).toBe('light')
  })

  it('updates when the system scheme changes and the choice is still System', async () => {
    const media = installMatchMedia({ dark: false })
    renderApp('/')
    expect(await screen.findByRole('button', { name: 'Theme: System' })).toBeInTheDocument()
    expect(document.documentElement).not.toHaveClass('dark')

    act(() => {
      media.setDark(true)
    })

    expect(document.documentElement).toHaveClass('dark')
    expect(document.documentElement.style.colorScheme).toBe('dark')
    expect(localStorage.getItem(themeStorageKey)).toBeNull()
  })

  it('keeps an explicit light choice when the system is dark', async () => {
    const user = userEvent.setup()
    const media = installMatchMedia({ dark: true })
    renderApp('/')

    await user.click(await screen.findByRole('button', { name: 'Theme: System' }))
    await user.click(screen.getByRole('option', { name: 'Light' }))

    expect(localStorage.getItem(themeStorageKey)).toBe('light')
    expect(document.documentElement).not.toHaveClass('dark')
    expect(document.documentElement.dataset.theme).toBe('light')
    expect(document.documentElement.style.colorScheme).toBe('light')

    act(() => {
      media.setDark(true)
    })

    expect(document.documentElement).not.toHaveClass('dark')
  })

  it('saves Dark and applies it again on the next visit', async () => {
    const user = userEvent.setup()
    installMatchMedia({ dark: false })
    const first = renderApp('/')

    await user.click(await screen.findByRole('button', { name: 'Theme: System' }))
    await user.click(screen.getByRole('option', { name: 'Dark' }))
    expect(localStorage.getItem(themeStorageKey)).toBe('dark')
    expect(document.documentElement).toHaveClass('dark')
    expect(document.documentElement.style.colorScheme).toBe('dark')
    first.unmount()

    useUiStore.setState({ theme: readStoredTheme() })
    renderApp('/')

    expect(await screen.findByRole('button', { name: 'Theme: Dark' })).toBeInTheDocument()
    expect(document.documentElement).toHaveClass('dark')
    expect(document.documentElement.dataset.theme).toBe('dark')
  })

  it('selects a theme from the keyboard', async () => {
    const user = userEvent.setup()
    installMatchMedia({ dark: false })
    renderApp('/')

    const trigger = await screen.findByRole('button', { name: 'Theme: System' })
    trigger.focus()
    await user.keyboard('{ArrowDown}')
    expect(screen.getByRole('listbox', { name: 'Theme' })).toBeInTheDocument()
    await user.keyboard('{ArrowDown}{ArrowDown}{Enter}')

    expect(localStorage.getItem(themeStorageKey)).toBe('dark')
    expect(document.documentElement).toHaveClass('dark')
    expect(trigger).toHaveFocus()
  })

  it('shows the theme control on the reduced sign-in header', async () => {
    installMatchMedia({ dark: false, wide: false })
    renderApp('/login')

    expect(await screen.findByRole('heading', { name: 'Enter your phone number' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Theme: System' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Language: English' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Home' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Sign in' })).not.toBeInTheDocument()
  })

  it('applies the saved theme from the page script before the app module', () => {
    const html = pageHtml
    const scriptAt = html.indexOf(themeStorageKey)
    const moduleAt = html.indexOf('/src/main.tsx')

    expect(scriptAt).toBeGreaterThan(-1)
    expect(scriptAt).toBeLessThan(moduleAt)
    expect(html).toContain('prefers-color-scheme: dark')
    expect(html).toContain('colorScheme')
    expect(html).toContain("root.classList.toggle('dark', dark)")
  })
})
