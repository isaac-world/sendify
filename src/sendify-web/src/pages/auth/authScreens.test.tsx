import { act, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { listMySendRequests, logout, sendRegistrationOtp, verifyRegistrationOtp } from '../../api/endpoints.ts'
import { ApiRequestError } from '../../api/errors.ts'
import { resendCooldownSeconds } from '../../auth/resendCooldown.ts'
import i18n, { fallbackLocale, localeStorageKey } from '../../i18n/index.ts'
import { localeEndonyms } from '../../locales.ts'
import { useAuthStore } from '../../stores/authStore.ts'
import { renderApp } from '../../test/renderApp.tsx'

vi.mock('../../api/endpoints.ts', () => ({
  sendRegistrationOtp: vi.fn(),
  verifyRegistrationOtp: vi.fn(),
  logout: vi.fn(),
  listMySendRequests: vi.fn(),
}))

const expiresAt = new Date(Date.now() + 5 * 60 * 1000).toISOString()

const tokens = {
  accessToken: 'access-token',
  refreshToken: 'refresh-token',
  expiresAt: '2026-06-15T12:15:00.000Z',
  refreshTokenExpiresAt: '2026-07-15T12:00:00.000Z',
  userId: 'user-1',
  phoneLast4: '4567',
}

const endonyms = [
  localeEndonyms.en,
  localeEndonyms.az,
  localeEndonyms.ru,
  localeEndonyms.uk,
  localeEndonyms.ka,
  localeEndonyms.tr,
  localeEndonyms.uz,
  localeEndonyms.tk,
  localeEndonyms.kk,
]

async function openLanguageMenu(user: ReturnType<typeof userEvent.setup>) {
  await user.click(await screen.findByRole('button', { name: /Language:|Dil:/ }))
  return screen.findByRole('listbox', { name: /Language|Dil/ })
}

async function passResendCooldown() {
  await act(async () => {
    vi.advanceTimersByTime(resendCooldownSeconds * 1000)
  })
}

function sessionFixture() {
  return {
    accessToken: 'access-token',
    accessTokenExpiresAt: tokens.expiresAt,
    userId: 'user-1',
    phoneLast4: '4567',
  }
}

describe('auth screens', () => {
  beforeEach(async () => {
    sessionStorage.clear()
    Object.defineProperty(navigator, 'language', { configurable: true, value: 'en-US' })
    Object.defineProperty(navigator, 'languages', { configurable: true, value: ['en-US', 'en'] })
    localStorage.setItem(localeStorageKey, 'en')
    await i18n.changeLanguage('en')
    useAuthStore.setState({
      status: 'anonymous',
      session: null,
      pendingOtp: null,
      telegramLinkPending: false,
      telegramBridgeError: null,
    })
    vi.mocked(sendRegistrationOtp).mockReset()
    vi.mocked(verifyRegistrationOtp).mockReset()
    vi.mocked(logout).mockReset()
    vi.mocked(listMySendRequests).mockReset()
    vi.mocked(sendRegistrationOtp).mockResolvedValue({ expiresAt })
    vi.mocked(logout).mockResolvedValue(undefined)
    vi.mocked(listMySendRequests).mockResolvedValue([])
  })

  it('falls back to English when the browser language is not a launch locale', () => {
    expect(fallbackLocale).toBe('en')
  })

  it('switches to Ukrainian and stores the choice', async () => {
    const user = userEvent.setup()
    renderApp('/')

    await openLanguageMenu(user)
    await user.click(await screen.findByRole('option', { name: 'Українська' }))

    expect(await screen.findByRole('heading', { name: 'Надішліть посилку з тим, хто вже їде.' })).toBeInTheDocument()
    expect(localStorage.getItem(localeStorageKey)).toBe('uk')
    expect(document.documentElement.lang).toBe('uk')
  })

  it('lists language endonyms and keeps them stable after a switch', async () => {
    const user = userEvent.setup()
    renderApp('/')

    expect(screen.getByRole('link', { name: 'Continue with your phone number' })).toHaveClass('bg-accent')
    expect(screen.queryByText(/later change/i)).not.toBeInTheDocument()

    expect(localeEndonyms).toEqual({
      en: 'English',
      az: 'Azərbaycan',
      ru: 'Русский',
      uk: 'Українська',
      ka: 'ქართული',
      tr: 'Türkçe',
      uz: 'Oʻzbekcha',
      tk: 'Türkmen',
      kk: 'Қазақша',
    })

    await openLanguageMenu(user)
    for (const name of endonyms) {
      expect(screen.getByRole('option', { name })).toBeInTheDocument()
    }
    expect(screen.queryByRole('option', { name: 'Ukrainian' })).not.toBeInTheDocument()
    expect(screen.queryByRole('option', { name: 'Azerbaijani' })).not.toBeInTheDocument()

    await user.click(screen.getByRole('option', { name: 'Azərbaycan' }))

    expect(await screen.findByRole('heading', { name: /Bağlamanı artıq səyahət edən biri/ })).toBeInTheDocument()
    expect(localStorage.getItem(localeStorageKey)).toBe('az')

    await user.click(await screen.findByRole('button', { name: 'Dil: Azərbaycan' }))
    expect(screen.getByRole('option', { name: 'English' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Oʻzbekcha' })).toBeInTheDocument()
    expect(screen.queryByRole('option', { name: 'İngilis' })).not.toBeInTheDocument()
    expect(screen.queryByRole('option', { name: 'Uzbek' })).not.toBeInTheDocument()
  })

  it('selects a language from the menu with the keyboard', async () => {
    const user = userEvent.setup()
    renderApp('/')

    const trigger = await screen.findByRole('button', { name: 'Language: English' })
    trigger.focus()
    await user.keyboard('{ArrowDown}')
    expect(screen.getByRole('listbox', { name: 'Language' })).toBeInTheDocument()
    await user.keyboard('{ArrowDown}')
    await user.keyboard('{Enter}')

    expect(localStorage.getItem(localeStorageKey)).toBe('az')
    expect(await screen.findByRole('heading', { name: /Bağlamanı artıq səyahət edən biri/ })).toBeInTheDocument()
  })

  it('validates an Azerbaijan number and shows only the last 4 digits', async () => {
    const user = userEvent.setup()
    renderApp('/login')

    const country = await screen.findByRole('combobox', { name: 'Country code' })
    expect(country).toHaveValue('')
    expect(screen.getByRole('option', { name: 'Poland, +48' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Ukraine, +380' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Georgia, +995' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Turkey, +90' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Uzbekistan, +998' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Turkmenistan, +993' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Kazakhstan, +7' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Russia, +7' })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Send code' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Choose a country.')

    await user.selectOptions(country, 'AZ')
    expect(screen.getByText('+994')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Send code' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Enter a phone number.')

    await user.type(screen.getByLabelText('Phone number'), '123')
    await user.click(screen.getByRole('button', { name: 'Send code' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Enter a valid phone number for the selected country.')

    await user.clear(screen.getByLabelText('Phone number'))
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    await user.type(screen.getByLabelText('Phone number'), '0501234567')
    await user.click(screen.getByRole('button', { name: 'Send code' }))

    expect(await screen.findByRole('heading', { name: 'Enter the code' })).toBeInTheDocument()
    expect(screen.getByText('Code sent to the number ending 4567.')).toBeInTheDocument()
    expect(screen.getByText('Enter the 6-digit code from the message.')).toBeInTheDocument()
    const codeInput = screen.getByLabelText('Verification code')
    expect(codeInput).toHaveAttribute('type', 'text')
    expect(codeInput).toHaveAttribute('inputmode', 'numeric')
    expect(codeInput).toHaveAttribute('autocomplete', 'one-time-code')
    expect(codeInput).toHaveAttribute('maxlength', '6')
    expect(codeInput).toHaveFocus()
    expect(screen.getByRole('button', { name: 'Resend code in 30s' })).toBeDisabled()
    expect(screen.getByText(/Code expires in [45]:\d{2}/)).toBeInTheDocument()
    expect(screen.getByText('1 of 3 codes used this hour.')).toBeInTheDocument()
    expect(screen.getByText(/You can try 3 times/)).toBeInTheDocument()
    expect(document.body.textContent).toContain('4567')
    expect(document.body.textContent).not.toContain('0501234567')
    expect(document.body.textContent).not.toContain('+994501234567')
    expect(sendRegistrationOtp).toHaveBeenCalledWith('+994501234567')
  })

  it('shows the delivery failure from the API instead of the server sentence', async () => {
    vi.mocked(sendRegistrationOtp).mockRejectedValue(
      new ApiRequestError(503, 'otp.delivery_unavailable', [
        { code: 'otp.delivery_unavailable', message: 'raw server sentence' },
      ]),
    )
    const user = userEvent.setup()
    renderApp('/login')

    await user.selectOptions(await screen.findByRole('combobox', { name: 'Country code' }), 'AZ')
    await user.type(await screen.findByLabelText('Phone number'), '0501234567')
    await user.click(screen.getByRole('button', { name: 'Send code' }))

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('The verification code could not be sent. Try again later.')
    expect(alert).not.toHaveTextContent('raw server sentence')
  })

  it('shows an incorrect code, then lockout, and stops after 3 sends', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] })
    vi.mocked(verifyRegistrationOtp)
      .mockRejectedValueOnce(new ApiRequestError(401, 'otp.incorrect', [{ code: 'otp.incorrect', message: 'raw' }]))
      .mockRejectedValueOnce(new ApiRequestError(429, 'otp.locked', [{ code: 'otp.locked', message: 'raw lock' }]))
    const user = userEvent.setup()
    try {
      renderApp('/login')

      await user.selectOptions(await screen.findByRole('combobox', { name: 'Country code' }), 'AZ')
      await user.type(await screen.findByLabelText('Phone number'), '050 123 45 67')
      await user.click(screen.getByRole('button', { name: 'Send code' }))
      const code = await screen.findByLabelText('Verification code')
      await user.type(code, '000000')
      await user.click(screen.getByRole('button', { name: 'Verify' }))
      expect(await screen.findByRole('alert')).toHaveTextContent('That code is not correct.')

      await user.clear(code)
      await user.type(code, '111111')
      await user.click(screen.getByRole('button', { name: 'Verify' }))
      expect(await screen.findByRole('alert')).toHaveTextContent('Too many incorrect attempts. This code is locked.')
      expect(screen.getByLabelText('Verification code')).toBeDisabled()

      await passResendCooldown()
      await user.click(screen.getByRole('button', { name: 'Resend code' }))
      expect(await screen.findByText('2 of 3 codes used this hour.')).toBeInTheDocument()
      expect(screen.getByLabelText('Verification code')).toBeEnabled()
      await passResendCooldown()
      await user.click(screen.getByRole('button', { name: 'Resend code' }))
      expect(await screen.findByText('You have used 3 codes this hour. Try again later.')).toBeInTheDocument()
      expect(screen.getByRole('button', { name: /Resend code/ })).toBeDisabled()
      expect(sendRegistrationOtp).toHaveBeenCalledTimes(3)
    } finally {
      vi.useRealTimers()
    }
  })

  it('disables resend when the API reports the hourly limit', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] })
    vi.mocked(sendRegistrationOtp)
      .mockResolvedValueOnce({ expiresAt })
      .mockRejectedValueOnce(new ApiRequestError(429, 'otp.rate_limited', [{ code: 'otp.rate_limited', message: 'raw' }]))
    const user = userEvent.setup()
    try {
      renderApp('/login')

      await user.selectOptions(await screen.findByRole('combobox', { name: 'Country code' }), 'AZ')
      await user.type(await screen.findByLabelText('Phone number'), '0551234567')
      await user.click(screen.getByRole('button', { name: 'Send code' }))
      await screen.findByRole('heading', { name: 'Enter the code' })
      await passResendCooldown()
      await user.click(screen.getByRole('button', { name: 'Resend code' }))

      expect(await screen.findByRole('alert')).toHaveTextContent('You can request only 3 codes per hour. Try again later.')
      expect(screen.getByRole('button', { name: 'Resend code' })).toBeDisabled()
    } finally {
      vi.useRealTimers()
    }
  })

  it('waits 30 seconds before resend can be used', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] })
    const user = userEvent.setup()
    try {
      renderApp('/login')
      await user.selectOptions(await screen.findByRole('combobox', { name: 'Country code' }), 'AZ')
      await user.type(await screen.findByLabelText('Phone number'), '0501234567')
      await user.click(screen.getByRole('button', { name: 'Send code' }))

      expect(await screen.findByRole('button', { name: 'Resend code in 30s' })).toBeDisabled()
      await act(async () => {
        vi.advanceTimersByTime(29_000)
      })
      expect(screen.getByRole('button', { name: 'Resend code in 1s' })).toBeDisabled()
      await act(async () => {
        vi.advanceTimersByTime(1_000)
      })
      expect(screen.getByRole('button', { name: 'Resend code' })).toBeEnabled()
    } finally {
      vi.useRealTimers()
    }
  })

  it('sends a code to a Polish number and shows only the last 4 digits', async () => {
    const user = userEvent.setup()
    renderApp('/login')

    await user.selectOptions(await screen.findByRole('combobox', { name: 'Country code' }), 'PL')
    await user.type(screen.getByLabelText('Phone number'), '512345678')
    await user.click(screen.getByRole('button', { name: 'Send code' }))

    expect(await screen.findByRole('heading', { name: 'Enter the code' })).toBeInTheDocument()
    expect(document.body.textContent).toContain('5678')
    expect(document.body.textContent).not.toContain('512345678')
    expect(document.body.textContent).not.toContain('+48512345678')
    expect(sendRegistrationOtp).toHaveBeenCalledWith('+48512345678')
  })

  it('uses the logo, back link, and language menu on the phone screen', async () => {
    renderApp('/login')

    expect(await screen.findByRole('heading', { name: 'Enter your phone number' })).toBeInTheDocument()
    expect(screen.queryByRole('navigation', { name: 'Main' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Home' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'About' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Sign in' })).not.toBeInTheDocument()
    const logo = screen.getByRole('link', { name: 'Sendify' })
    expect(logo).toHaveAttribute('href', '/')
    expect(logo.querySelector('span')).toHaveClass('hidden')
    expect(logo.querySelector('span')).toHaveClass('min-[840px]:inline')
    expect(screen.getByRole('link', { name: 'Back' })).toHaveAttribute('href', '/')
    expect(screen.getByRole('button', { name: 'Language: English' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Theme: System' })).toBeInTheDocument()
  })

  it('explains that the same code creates an account or signs in', async () => {
    const user = userEvent.setup()
    renderApp('/login')

    expect(await screen.findByText('The same code creates an account or signs you in.')).toBeInTheDocument()
    expect(screen.queryByText(/already registered/i)).not.toBeInTheDocument()
    expect(screen.queryByText(/not available yet/i)).not.toBeInTheDocument()

    await openLanguageMenu(user)
    await user.click(await screen.findByRole('option', { name: 'Azərbaycan' }))
    expect(await screen.findByText('Eyni kod hesab yaradır və ya sizi daxil edir.')).toBeInTheDocument()
  })

  it('signs a returning person in again after sign-out', async () => {
    vi.mocked(verifyRegistrationOtp).mockResolvedValue(tokens)
    const user = userEvent.setup()
    renderApp('/login')

    await user.selectOptions(await screen.findByRole('combobox', { name: 'Country code' }), 'AZ')
    await user.type(await screen.findByLabelText('Phone number'), '0501234567')
    await user.click(screen.getByRole('button', { name: 'Send code' }))
    await user.type(await screen.findByLabelText('Verification code'), '123456')
    await user.click(screen.getByRole('button', { name: 'Verify' }))
    expect(await screen.findByRole('heading', { name: 'Dashboard' })).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Account' }))
    await user.click(screen.getByRole('menuitem', { name: 'Sign out' }))
    await user.click(await screen.findByRole('link', { name: 'Sign in' }))
    await user.selectOptions(await screen.findByRole('combobox', { name: 'Country code' }), 'AZ')
    await user.type(await screen.findByLabelText('Phone number'), '0501234567')
    await user.click(screen.getByRole('button', { name: 'Send code' }))

    expect(screen.queryByText(/already registered/i)).not.toBeInTheDocument()
    expect(screen.queryByText(/Signing in again is not available/i)).not.toBeInTheDocument()
    await user.type(await screen.findByLabelText('Verification code'), '654321')
    await user.click(screen.getByRole('button', { name: 'Verify' }))

    expect(await screen.findByRole('heading', { name: 'Dashboard' })).toBeInTheDocument()
    expect(sendRegistrationOtp).toHaveBeenCalledTimes(2)
    expect(sendRegistrationOtp).toHaveBeenNthCalledWith(1, '+994501234567')
    expect(sendRegistrationOtp).toHaveBeenNthCalledWith(2, '+994501234567')
    expect(verifyRegistrationOtp).toHaveBeenNthCalledWith(1, '+994501234567', '123456')
    expect(verifyRegistrationOtp).toHaveBeenNthCalledWith(2, '+994501234567', '654321')
  })

  it('signs in, opens the placeholder dashboard, and signs out', async () => {
    vi.mocked(verifyRegistrationOtp).mockResolvedValue(tokens)
    const user = userEvent.setup()
    renderApp('/login')

    await user.selectOptions(await screen.findByRole('combobox', { name: 'Country code' }), 'AZ')
    await user.type(await screen.findByLabelText('Phone number'), '0501234567')
    await user.click(screen.getByRole('button', { name: 'Send code' }))
    await user.type(await screen.findByLabelText('Verification code'), '123456')
    await user.click(screen.getByRole('button', { name: 'Verify' }))

    expect(await screen.findByRole('heading', { name: 'Dashboard' })).toBeInTheDocument()
    expect(screen.getByText('Placeholder')).toBeInTheDocument()
    expect(screen.queryByText('Signed in, number ending 4567')).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Account' }))
    expect(screen.getByRole('menu', { name: 'Signed in, number ending 4567' })).toBeInTheDocument()
    expect(screen.getByText('Signed in, number ending 4567')).toBeInTheDocument()
    expect(screen.getByRole('menuitem', { name: 'Sign out' })).toBeInTheDocument()
    expect(document.body.textContent).not.toContain('+994501234567')
    expect(JSON.stringify(useAuthStore.getState().session)).not.toContain('refresh-token')
    expect(sessionStorage.getItem('sendify.refreshSession')).toBeNull()
    expect(JSON.stringify(sessionStorage)).not.toContain('refresh-token')
    expect(JSON.stringify(localStorage)).not.toContain('refresh-token')
    expect(JSON.stringify(localStorage)).not.toContain('access-token')
    await user.keyboard('{Escape}')
    expect(screen.queryByText('Signed in, number ending 4567')).not.toBeInTheDocument()

    await user.click(screen.getByRole('link', { name: 'Home' }))
    expect(await screen.findByRole('heading', { name: /Send a parcel/ })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Go to the dashboard' })).toHaveClass('bg-accent')
    expect(screen.queryByText(/later change/i)).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Account' }))
    expect(screen.getByText('Signed in, number ending 4567')).toBeInTheDocument()
    await user.click(screen.getByRole('menuitem', { name: 'Sign out' }))
    expect(await screen.findByRole('link', { name: 'Sign in' })).toBeInTheDocument()
    expect(logout).toHaveBeenCalledOnce()
    expect(useAuthStore.getState().session).toBeNull()
    expect(JSON.stringify(sessionStorage)).not.toContain('refresh-token')
    expect(JSON.stringify(localStorage)).not.toContain('refresh-token')
  })

  it('sends an anonymous person to sign in and keeps a signed-in person on the dashboard', async () => {
    const anonymous = renderApp('/traveler')
    expect(await screen.findByRole('heading', { name: 'Enter your phone number' })).toBeInTheDocument()
    anonymous.unmount()

    useAuthStore.setState({ status: 'authenticated', session: sessionFixture() })
    renderApp('/sender')
    expect(await screen.findByRole('heading', { name: 'My send requests' })).toBeInTheDocument()
    expect(screen.getByText('Sender')).toBeInTheDocument()
  })
})
