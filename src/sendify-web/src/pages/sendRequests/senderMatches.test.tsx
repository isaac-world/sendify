import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import {
  createContactEvent,
  getSendRequest,
  listMySendRequests,
  listSendRequestMatches,
} from '../../api/endpoints.ts'
import { ApiRequestError } from '../../api/errors.ts'
import type { SendRequestResponse, TripResponse } from '../../api/types.ts'
import i18n, { localeStorageKey } from '../../i18n/index.ts'
import { useAuthStore } from '../../stores/authStore.ts'
import { renderApp } from '../../test/renderApp.tsx'

vi.mock('../../api/endpoints.ts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../../api/endpoints.ts')>()
  return {
    ...actual,
    listMySendRequests: vi.fn(),
    getSendRequest: vi.fn(),
    listSendRequestMatches: vi.fn(),
    createContactEvent: vi.fn(),
  }
})

const requestId = '11111111-1111-4111-8111-111111111111'

const request: SendRequestResponse = {
  id: requestId,
  senderId: 'user-1',
  fromCity: 'Warszawa',
  fromCountry: 'PL',
  toCity: 'Kraków',
  toCountry: 'PL',
  deadline: '2027-01-04',
  parcelType: 'Documents',
  weightKg: 2,
  lengthCm: 20,
  widthCm: 10,
  heightCm: 4,
  notes: 'Handle with care.',
  status: 'Open',
}

const laterTrip: TripResponse = {
  id: '22222222-2222-4222-8222-222222222222',
  travelerId: 'traveler-2',
  fromCity: 'Warszawa',
  fromCountry: 'PL',
  toCity: 'Kraków',
  toCountry: 'PL',
  travelDate: '2027-01-03',
  acceptedParcelTypes: ['Documents', 'Fragile'],
  maxWeightKg: 8,
  priceAmount: null,
  priceCurrency: null,
  priceNegotiable: true,
  contactChannels: ['Telegram', 'Email'],
  notes: null,
  status: 'Active',
  expiresAt: '2027-01-05T20:00:00.000Z',
  travelerPhoneLast4: '4411',
}

const earlierTrip: TripResponse = {
  id: '33333333-3333-4333-8333-333333333333',
  travelerId: 'traveler-1',
  fromCity: 'Warszawa',
  fromCountry: 'PL',
  toCity: 'Kraków',
  toCountry: 'PL',
  travelDate: '2026-12-30',
  acceptedParcelTypes: ['Documents'],
  maxWeightKg: 5,
  priceAmount: 40,
  priceCurrency: 'EUR',
  priceNegotiable: false,
  contactChannels: ['WhatsApp', 'Call'],
  notes: 'No liquids.',
  status: 'Active',
  expiresAt: '2027-01-01T20:00:00.000Z',
  travelerPhoneLast4: '5678',
}

const freeTrip: TripResponse = {
  ...earlierTrip,
  id: '44444444-4444-4444-8444-444444444444',
  travelDate: '2026-12-31',
  priceAmount: null,
  priceCurrency: null,
  priceNegotiable: false,
  contactChannels: [],
  notes: null,
  travelerPhoneLast4: '9900',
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

describe('sender matches', () => {
  beforeEach(async () => {
    sessionStorage.clear()
    localStorage.setItem(localeStorageKey, 'en')
    await i18n.changeLanguage('en')
    useAuthStore.setState({ status: 'authenticated', session: sessionFixture(), pendingOtp: null })
    vi.mocked(listMySendRequests).mockReset()
    vi.mocked(getSendRequest).mockReset()
    vi.mocked(listSendRequestMatches).mockReset()
    vi.mocked(createContactEvent).mockReset()
    vi.mocked(listMySendRequests).mockResolvedValue([request])
    vi.mocked(getSendRequest).mockResolvedValue(request)
    vi.mocked(listSendRequestMatches).mockResolvedValue([laterTrip, earlierTrip])
    vi.mocked(createContactEvent).mockResolvedValue({
      id: 'contact-1',
      channel: 'WhatsApp',
      deeplink: 'https://wa.me/48512345678',
    })
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true })
    installMatchMedia(true)
    vi.stubGlobal(
      'open',
      vi.fn(() => window),
    )
  })

  it('opens matching travelers from a sender request card', async () => {
    const user = userEvent.setup()
    renderApp('/sender')

    const card = (await screen.findByText(/Warszawa, Poland to Kraków, Poland/)).closest('article')
    expect(card).not.toBeNull()
    const viewMatches = within(card as HTMLElement).getByRole('link', { name: 'View matches' })
    expect(viewMatches).toHaveAttribute('href', `/sender/requests/${requestId}/matches`)
    await user.click(viewMatches)

    expect(await screen.findByRole('heading', { name: 'Matching travelers' })).toBeInTheDocument()
    expect(getSendRequest).toHaveBeenCalledWith(requestId)
    expect(listSendRequestMatches).toHaveBeenCalledWith(requestId)
  })

  it('renders match trip cards with details, price, phone last 4, and a text status badge', async () => {
    renderApp(`/sender/requests/${requestId}/matches`)

    const list = await screen.findByRole('list', { name: 'Matching travelers' })
    expect(screen.getByRole('heading', { name: 'Matching travelers' })).toBeInTheDocument()
    expect(screen.getByText('Sender')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Back to sender' })).toHaveAttribute('href', '/sender')
    expect(screen.getByRole('article', { name: 'Send request' })).toHaveTextContent(
      'Warszawa, Poland to Kraków, Poland',
    )
    expect(screen.getByText(/Deadline/)).toBeInTheDocument()
    expect(screen.getByText('Documents')).toBeInTheDocument()
    expect(screen.getByText('2 kg')).toBeInTheDocument()

    expect(within(list).getAllByText(/Warszawa, Poland to Kraków, Poland/).length).toBeGreaterThan(0)
    expect(within(list).getAllByText('Active')).toHaveLength(2)
    expect(within(list).getByText('Documents, up to 5 kg')).toBeInTheDocument()
    expect(within(list).getByText('Documents, Fragile, up to 8 kg')).toBeInTheDocument()
    expect(within(list).getByText('€40.00')).toBeInTheDocument()
    expect(within(list).getByText('Negotiable')).toBeInTheDocument()
    expect(within(list).getByText('Number ending 5678')).toBeInTheDocument()
    expect(within(list).getByText('Number ending 4411')).toBeInTheDocument()
    expect(within(list).getByText('No liquids.')).toBeInTheDocument()
    expect(within(list).getAllByRole('button', { name: 'Contact' })).toHaveLength(2)
  })

  it('orders match cards by travel date ascending even when the API returns them out of order', async () => {
    renderApp(`/sender/requests/${requestId}/matches`)

    const list = await screen.findByRole('list', { name: 'Matching travelers' })
    const cards = within(list).getAllByRole('article')
    expect(cards).toHaveLength(2)
    expect(within(cards[0] as HTMLElement).getByText('Documents, up to 5 kg')).toBeInTheDocument()
    expect(within(cards[1] as HTMLElement).getByText('Documents, Fragile, up to 8 kg')).toBeInTheDocument()
  })

  it('hides Contact when a trip has no channels and shows Free when the price is empty', async () => {
    vi.mocked(listSendRequestMatches).mockResolvedValue([freeTrip])
    renderApp(`/sender/requests/${requestId}/matches`)

    const list = await screen.findByRole('list', { name: 'Matching travelers' })
    expect(within(list).getByText('Free')).toBeInTheDocument()
    expect(within(list).queryByRole('button', { name: 'Contact' })).not.toBeInTheDocument()
    expect(within(list).getByText('This traveler has no contact channels.')).toBeInTheDocument()
  })

  it('opens the contact sheet with only the traveler channels, then logs and opens the deeplink', async () => {
    const user = userEvent.setup()
    renderApp(`/sender/requests/${requestId}/matches`)

    const list = await screen.findByRole('list', { name: 'Matching travelers' })
    const firstCard = within(list).getAllByRole('article')[0] as HTMLElement
    await user.click(within(firstCard).getByRole('button', { name: 'Contact' }))

    const dialog = await screen.findByRole('dialog', { name: 'Contact traveler' })
    expect(dialog).toHaveAttribute('data-presentation', 'dialog')
    expect(within(dialog).getByRole('button', { name: 'WhatsApp' })).toBeInTheDocument()
    expect(within(dialog).getByRole('button', { name: 'Call' })).toBeInTheDocument()
    expect(within(dialog).queryByRole('button', { name: 'SMS' })).not.toBeInTheDocument()
    expect(within(dialog).queryByRole('button', { name: 'Telegram' })).not.toBeInTheDocument()
    expect(within(dialog).queryByRole('button', { name: 'Email' })).not.toBeInTheDocument()
    expect(within(dialog).getByRole('button', { name: 'WhatsApp' }).querySelector('svg')).not.toBeNull()
    expect(within(dialog).getByRole('button', { name: 'Close' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Close contact sheet' })).toBeInTheDocument()

    await user.keyboard('{Escape}')
    expect(screen.queryByRole('dialog', { name: 'Contact traveler' })).not.toBeInTheDocument()

    await user.click(within(firstCard).getByRole('button', { name: 'Contact' }))
    const reopened = await screen.findByRole('dialog', { name: 'Contact traveler' })
    await user.click(within(reopened).getByRole('button', { name: 'WhatsApp' }))

    await waitFor(() => {
      expect(createContactEvent).toHaveBeenCalledWith({
        tripId: earlierTrip.id,
        sendRequestId: requestId,
        channel: 'WhatsApp',
      })
    })
    expect(window.open).toHaveBeenCalledWith('https://wa.me/48512345678', '_blank', 'noopener,noreferrer')
    expect(await screen.findByRole('link', { name: 'Open WhatsApp' })).toHaveAttribute(
      'href',
      'https://wa.me/48512345678',
    )
  })

  it('uses a bottom sheet for contact on phone widths', async () => {
    installMatchMedia(false)
    const user = userEvent.setup()
    renderApp(`/sender/requests/${requestId}/matches`)

    const list = await screen.findByRole('list', { name: 'Matching travelers' })
    await user.click(within(list).getAllByRole('button', { name: 'Contact' })[0] as HTMLElement)

    expect(await screen.findByRole('dialog', { name: 'Contact traveler' })).toHaveAttribute(
      'data-presentation',
      'sheet',
    )
  })

  it('shows an inline problem when logging contact fails', async () => {
    vi.mocked(createContactEvent).mockRejectedValue(
      new ApiRequestError(422, 'contact.trip_unavailable', [
        { code: 'contact.trip_unavailable', message: 'raw server sentence' },
      ]),
    )
    const user = userEvent.setup()
    renderApp(`/sender/requests/${requestId}/matches`)

    const list = await screen.findByRole('list', { name: 'Matching travelers' })
    await user.click(within(list).getAllByRole('button', { name: 'Contact' })[0] as HTMLElement)
    const dialog = await screen.findByRole('dialog', { name: 'Contact traveler' })
    await user.click(within(dialog).getByRole('button', { name: 'WhatsApp' }))

    expect(await within(dialog).findByRole('alert')).toHaveTextContent(
      'This trip is no longer available for contact.',
    )
    expect(screen.queryByText('raw server sentence')).not.toBeInTheDocument()
    expect(screen.getByRole('dialog', { name: 'Contact traveler' })).toBeInTheDocument()
    expect(window.open).not.toHaveBeenCalled()
  })

  it('shows a skeleton while the request and matches load', async () => {
    let resolveRequest: (value: SendRequestResponse) => void = () => {}
    let resolveMatches: (value: TripResponse[]) => void = () => {}
    vi.mocked(getSendRequest).mockReturnValue(
      new Promise((resolve) => {
        resolveRequest = resolve
      }),
    )
    vi.mocked(listSendRequestMatches).mockReturnValue(
      new Promise((resolve) => {
        resolveMatches = resolve
      }),
    )

    renderApp(`/sender/requests/${requestId}/matches`)
    expect(await screen.findByText('Loading matching travelers.')).toBeInTheDocument()
    expect(document.querySelector('[aria-busy="true"]')).not.toBeNull()

    resolveRequest(request)
    resolveMatches([earlierTrip])
    expect(await screen.findByRole('list', { name: 'Matching travelers' })).toBeInTheDocument()
  })

  it('shows a specific empty state with one action back to the sender dashboard', async () => {
    vi.mocked(listSendRequestMatches).mockResolvedValue([])
    renderApp(`/sender/requests/${requestId}/matches`)

    expect(await screen.findByRole('heading', { name: 'No matching travelers yet' })).toBeInTheDocument()
    const actions = screen.getAllByRole('link', { name: 'Back to sender' })
    const primary = actions.find((link) => link.className.includes('bg-accent'))
    expect(primary).toBeDefined()
    expect(primary).toHaveAttribute('href', '/sender')
    expect(actions.filter((link) => link.className.includes('bg-accent'))).toHaveLength(1)
  })

  it('shows a problem message with retry when matches fail to load', async () => {
    vi.mocked(listSendRequestMatches).mockRejectedValueOnce(
      new ApiRequestError(403, 'send_request.not_owner', [
        { code: 'send_request.not_owner', message: 'raw server sentence' },
      ]),
    )
    vi.mocked(listSendRequestMatches).mockResolvedValueOnce([earlierTrip])
    const user = userEvent.setup()
    renderApp(`/sender/requests/${requestId}/matches`)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Only the sender who posted the request can change it.',
    )
    expect(screen.queryByText('raw server sentence')).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Retry' }))
    expect(await screen.findByRole('list', { name: 'Matching travelers' })).toBeInTheDocument()
    expect(listSendRequestMatches).toHaveBeenCalledTimes(2)
  })

  it('shows a network message with retry when the request cannot reach the service', async () => {
    vi.mocked(getSendRequest).mockRejectedValueOnce(
      new ApiRequestError(0, 'network', [{ code: 'network', message: '' }]),
    )
    vi.mocked(listSendRequestMatches).mockRejectedValueOnce(
      new ApiRequestError(0, 'network', [{ code: 'network', message: '' }]),
    )
    vi.mocked(getSendRequest).mockResolvedValueOnce(request)
    vi.mocked(listSendRequestMatches).mockResolvedValueOnce([earlierTrip])
    const user = userEvent.setup()
    renderApp(`/sender/requests/${requestId}/matches`)

    expect(await screen.findByRole('alert')).toHaveTextContent('The service could not be reached.')
    await user.click(screen.getByRole('button', { name: 'Retry' }))
    expect(await screen.findByRole('list', { name: 'Matching travelers' })).toBeInTheDocument()
  })

  it('shows a not-found state when the send request id is invalid', async () => {
    vi.mocked(getSendRequest).mockRejectedValue(
      new ApiRequestError(404, 'send_request.not_found', [
        { code: 'send_request.not_found', message: 'missing' },
      ]),
    )
    vi.mocked(listSendRequestMatches).mockRejectedValue(
      new ApiRequestError(404, 'send_request.not_found', [
        { code: 'send_request.not_found', message: 'missing' },
      ]),
    )
    renderApp('/sender/requests/not-a-request/matches')

    expect(await screen.findByRole('heading', { name: 'This send request is not available' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Retry' })).not.toBeInTheDocument()
    const primary = screen
      .getAllByRole('link', { name: 'Back to sender' })
      .find((link) => link.className.includes('bg-accent'))
    expect(primary).toHaveAttribute('href', '/sender')
  })
})
