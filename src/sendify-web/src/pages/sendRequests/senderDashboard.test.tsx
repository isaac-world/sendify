import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { closeSendRequest, listMySendRequests } from '../../api/endpoints.ts'
import { ApiRequestError } from '../../api/errors.ts'
import type { SendRequestResponse } from '../../api/types.ts'
import i18n, { localeStorageKey } from '../../i18n/index.ts'
import { useAuthStore } from '../../stores/authStore.ts'
import { renderApp } from '../../test/renderApp.tsx'

vi.mock('../../api/endpoints.ts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../../api/endpoints.ts')>()
  return {
    ...actual,
    listMySendRequests: vi.fn(),
    closeSendRequest: vi.fn(),
  }
})

const openRequest: SendRequestResponse = {
  id: 'request-open',
  senderId: 'user-1',
  fromCity: 'Bakı',
  fromCountry: 'AZ',
  toCity: 'Gəncə',
  toCountry: 'AZ',
  deadline: '2026-12-30',
  parcelType: 'Documents',
  weightKg: 2,
  lengthCm: 20,
  widthCm: 10,
  heightCm: 4,
  notes: 'Handle with care.',
  status: 'Open',
}

const matchedRequest: SendRequestResponse = {
  ...openRequest,
  id: 'request-matched',
  fromCity: 'Tbilisi',
  fromCountry: 'GE',
  toCity: 'İstanbul',
  toCountry: 'TR',
  parcelType: 'Fragile',
  weightKg: 1.5,
  lengthCm: null,
  widthCm: null,
  heightCm: null,
  notes: null,
  status: 'Matched',
}

const closedRequest: SendRequestResponse = {
  ...openRequest,
  id: 'request-closed',
  fromCity: 'Warszawa',
  fromCountry: 'PL',
  toCity: 'Kraków',
  toCountry: 'PL',
  notes: null,
  lengthCm: null,
  widthCm: null,
  heightCm: null,
  status: 'Closed',
}

function sessionFixture() {
  return {
    accessToken: 'access-token',
    accessTokenExpiresAt: '2026-12-24T18:00:00.000Z',
    refreshToken: 'refresh-token',
    refreshTokenExpiresAt: '2027-01-24T12:00:00.000Z',
    userId: 'user-1',
    phoneLast4: '5678',
  }
}

function installMatchMedia(wide: boolean) {
  window.matchMedia = ((query: string) => {
    const matches = query.includes('min-width: 600px')
      ? wide
      : query.includes('min-width')
        ? true
        : false
    return {
      matches,
      media: query,
      onchange: null,
      addListener: () => {},
      removeListener: () => {},
      addEventListener: () => {},
      removeEventListener: () => {},
      dispatchEvent: () => true,
    }
  }) as unknown as typeof window.matchMedia
}

describe('sender dashboard', () => {
  beforeEach(async () => {
    sessionStorage.clear()
    localStorage.setItem(localeStorageKey, 'en')
    await i18n.changeLanguage('en')
    useAuthStore.setState({ status: 'authenticated', session: sessionFixture(), pendingOtp: null })
    vi.mocked(listMySendRequests).mockReset()
    vi.mocked(closeSendRequest).mockReset()
    vi.mocked(listMySendRequests).mockResolvedValue([openRequest, matchedRequest, closedRequest])
    vi.mocked(closeSendRequest).mockImplementation(async (id) => {
      const source = [openRequest, matchedRequest, closedRequest].find((request) => request.id === id)
      if (!source) {
        throw new Error('missing request')
      }
      return { ...source, status: 'Closed' }
    })
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true })
    installMatchMedia(true)
  })

  it('renders the sender request cards with route, details, and status text', async () => {
    renderApp('/sender')

    expect(await screen.findByRole('heading', { name: 'My send requests' })).toBeInTheDocument()
    expect(screen.getByText('Sender')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Post a send request' })).toHaveClass('bg-accent')
    expect(screen.getByRole('link', { name: 'Post a send request' })).toHaveAttribute(
      'href',
      '/sender/requests/new',
    )

    const list = await screen.findByRole('list', { name: 'Your send requests' })
    expect(within(list).getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/)).toBeInTheDocument()
    expect(within(list).getByText('Open')).toBeInTheDocument()
    expect(within(list).getByText('Matched')).toBeInTheDocument()
    expect(within(list).getByText('Closed')).toBeInTheDocument()
    expect(within(list).getAllByText('Documents').length).toBeGreaterThan(0)
    expect(within(list).getByText('Fragile')).toBeInTheDocument()
    expect(within(list).getAllByText('2 kg').length).toBeGreaterThan(0)
    expect(within(list).getByText('1.5 kg')).toBeInTheDocument()
    expect(within(list).getByText('20 × 10 × 4 cm')).toBeInTheDocument()
    expect(within(list).getByText('Handle with care.')).toBeInTheDocument()
    expect(within(list).getAllByRole('button', { name: 'Close request' })[0]).toBeEnabled()
    expect(within(list).getAllByRole('link', { name: 'View matches' })[0]).toHaveAttribute(
      'href',
      '/sender/requests/request-open/matches',
    )
  })

  it('hides the close action on a closed request', async () => {
    renderApp('/sender')
    await screen.findByRole('list', { name: 'Your send requests' })

    const closed = screen.getByText('This request is closed.').closest('article')
    expect(closed).not.toBeNull()
    expect(within(closed as HTMLElement).queryByRole('button', { name: 'Close request' })).not.toBeInTheDocument()
    expect(within(closed as HTMLElement).getByRole('link', { name: 'View matches' })).toHaveAttribute(
      'href',
      '/sender/requests/request-closed/matches',
    )
  })

  it('shows a skeleton while requests load', async () => {
    let resolveRequests: (requests: SendRequestResponse[]) => void = () => {}
    vi.mocked(listMySendRequests).mockReturnValue(
      new Promise((resolve) => {
        resolveRequests = resolve
      }),
    )

    renderApp('/sender')
    expect(await screen.findByText('Loading your send requests.')).toBeInTheDocument()
    expect(document.querySelector('[aria-busy="true"]')).not.toBeNull()

    resolveRequests([openRequest])
    expect(await screen.findByRole('list', { name: 'Your send requests' })).toBeInTheDocument()
  })

  it('shows a specific empty state with one primary action', async () => {
    vi.mocked(listMySendRequests).mockResolvedValue([])
    renderApp('/sender')

    expect(await screen.findByRole('heading', { name: 'No send requests yet' })).toBeInTheDocument()
    const actions = screen.getAllByRole('link', { name: 'Post a send request' })
    expect(actions).toHaveLength(1)
    expect(actions[0]).toHaveClass('bg-accent')
    expect(actions[0]).toHaveAttribute('href', '/sender/requests/new')
  })

  it('shows an error with retry when the list fails', async () => {
    vi.mocked(listMySendRequests).mockRejectedValueOnce(
      new ApiRequestError(0, 'network', [{ code: 'network', message: '' }]),
    )
    vi.mocked(listMySendRequests).mockResolvedValueOnce([openRequest])
    const user = userEvent.setup()
    renderApp('/sender')

    expect(await screen.findByRole('alert')).toHaveTextContent('Send requests could not be loaded')
    await user.click(screen.getByRole('button', { name: 'Retry' }))
    expect(await screen.findByRole('list', { name: 'Your send requests' })).toBeInTheDocument()
    expect(listMySendRequests).toHaveBeenCalledTimes(2)
  })

  it('keeps the posted confirmation when returning from the form', async () => {
    renderApp('/sender', { requestPosted: true })

    expect(await screen.findByRole('status')).toHaveTextContent(
      'Send request posted. Travelers on the same route can match it.',
    )
  })

  it('asks for confirmation before closing, including Escape dismiss', async () => {
    const user = userEvent.setup()
    renderApp('/sender')
    await screen.findByRole('list', { name: 'Your send requests' })

    const openCard = screen.getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/).closest('article')
    await user.click(within(openCard as HTMLElement).getByRole('button', { name: 'Close request' }))

    const dialog = await screen.findByRole('dialog', { name: 'Close this request?' })
    expect(dialog).toHaveAttribute('data-presentation', 'dialog')
    expect(within(dialog).getByText(/Closing is permanent/)).toBeInTheDocument()

    await user.keyboard('{Escape}')
    expect(screen.queryByRole('dialog', { name: 'Close this request?' })).not.toBeInTheDocument()
    expect(closeSendRequest).not.toHaveBeenCalled()

    await user.click(within(openCard as HTMLElement).getByRole('button', { name: 'Close request' }))
    const confirm = await screen.findByRole('dialog', { name: 'Close this request?' })
    await user.click(within(confirm).getByRole('button', { name: 'Close request' }))

    await waitFor(() => {
      expect(closeSendRequest).toHaveBeenCalledWith('request-open')
    })
    const closedCard = (await screen.findByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/)).closest('article')
    expect(closedCard).not.toBeNull()
    expect(within(closedCard as HTMLElement).getByText('This request is closed.')).toBeInTheDocument()
    expect(within(closedCard as HTMLElement).queryByRole('button', { name: 'Close request' })).not.toBeInTheDocument()
  })

  it('uses a bottom sheet for close confirmation on phone widths', async () => {
    installMatchMedia(false)
    const user = userEvent.setup()
    renderApp('/sender')
    await screen.findByRole('list', { name: 'Your send requests' })

    const openCard = screen.getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/).closest('article')
    await user.click(within(openCard as HTMLElement).getByRole('button', { name: 'Close request' }))

    expect(await screen.findByRole('dialog', { name: 'Close this request?' })).toHaveAttribute(
      'data-presentation',
      'sheet',
    )
  })

  it('shows an inline problem when closing a request fails', async () => {
    vi.mocked(closeSendRequest).mockRejectedValue(
      new ApiRequestError(422, 'send_request.invalid_status_transition', [
        { code: 'send_request.invalid_status_transition', message: 'raw server sentence' },
      ]),
    )
    const user = userEvent.setup()
    renderApp('/sender')
    await screen.findByRole('list', { name: 'Your send requests' })

    const openCard = screen.getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/).closest('article')
    await user.click(within(openCard as HTMLElement).getByRole('button', { name: 'Close request' }))
    const confirm = await screen.findByRole('dialog', { name: 'Close this request?' })
    await user.click(within(confirm).getByRole('button', { name: 'Close request' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('That status change is not allowed.')
    expect(screen.queryByText('raw server sentence')).not.toBeInTheDocument()
    expect(within(openCard as HTMLElement).getByText('Open')).toBeInTheDocument()
  })

  it('links each send request to its matching travelers', async () => {
    renderApp('/sender')
    await screen.findByRole('list', { name: 'Your send requests' })

    expect(screen.queryByRole('button', { name: /contact/i })).not.toBeInTheDocument()
    const openCard = screen.getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/).closest('article')
    expect(within(openCard as HTMLElement).getByRole('link', { name: 'View matches' })).toHaveAttribute(
      'href',
      '/sender/requests/request-open/matches',
    )
  })
})
