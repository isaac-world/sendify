import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { getTrip, listMyTrips, listTripMatches } from '../../api/endpoints.ts'
import { ApiRequestError } from '../../api/errors.ts'
import type { SendRequestResponse, TripResponse } from '../../api/types.ts'
import i18n, { localeStorageKey } from '../../i18n/index.ts'
import { useAuthStore } from '../../stores/authStore.ts'
import { renderApp } from '../../test/renderApp.tsx'

vi.mock('../../api/endpoints.ts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../../api/endpoints.ts')>()
  return {
    ...actual,
    listMyTrips: vi.fn(),
    getTrip: vi.fn(),
    listTripMatches: vi.fn(),
  }
})

const tripId = '11111111-1111-4111-8111-111111111111'

const trip: TripResponse = {
  id: tripId,
  travelerId: 'user-1',
  fromCity: 'Warszawa',
  fromCountry: 'PL',
  toCity: 'Kraków',
  toCountry: 'PL',
  travelDate: '2026-12-30',
  acceptedParcelTypes: ['Documents', 'Fragile'],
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

const laterMatch: SendRequestResponse = {
  id: '22222222-2222-4222-8222-222222222222',
  senderId: 'sender-2',
  fromCity: 'Warszawa',
  fromCountry: 'PL',
  toCity: 'Kraków',
  toCountry: 'PL',
  deadline: '2027-01-04',
  parcelType: 'Fragile',
  weightKg: 1.5,
  lengthCm: null,
  widthCm: null,
  heightCm: null,
  notes: null,
  status: 'Open',
}

const earlierMatch: SendRequestResponse = {
  id: '33333333-3333-4333-8333-333333333333',
  senderId: 'sender-1',
  fromCity: 'Warszawa',
  fromCountry: 'PL',
  toCity: 'Kraków',
  toCountry: 'PL',
  deadline: '2026-12-31',
  parcelType: 'Documents',
  weightKg: 2,
  lengthCm: 20,
  widthCm: 10,
  heightCm: 4,
  notes: 'Handle with care.',
  status: 'Open',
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

describe('trip matches', () => {
  beforeEach(async () => {
    sessionStorage.clear()
    localStorage.setItem(localeStorageKey, 'en')
    await i18n.changeLanguage('en')
    useAuthStore.setState({ status: 'authenticated', session: sessionFixture(), pendingOtp: null })
    vi.mocked(listMyTrips).mockReset()
    vi.mocked(getTrip).mockReset()
    vi.mocked(listTripMatches).mockReset()
    vi.mocked(listMyTrips).mockResolvedValue([trip])
    vi.mocked(getTrip).mockResolvedValue(trip)
    vi.mocked(listTripMatches).mockResolvedValue([laterMatch, earlierMatch])
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true })
  })

  it('opens matching send requests from a traveler trip card', async () => {
    const user = userEvent.setup()
    renderApp('/traveler')

    const card = (await screen.findByText(/Warszawa, Poland to Kraków, Poland/)).closest('article')
    expect(card).not.toBeNull()
    const viewMatches = within(card as HTMLElement).getByRole('link', { name: 'View matches' })
    expect(viewMatches).toHaveAttribute('href', `/traveler/trips/${tripId}/matches`)
    await user.click(viewMatches)

    expect(await screen.findByRole('heading', { name: 'Matching send requests' })).toBeInTheDocument()
    expect(getTrip).toHaveBeenCalledWith(tripId)
    expect(listTripMatches).toHaveBeenCalledWith(tripId)
  })

  it('renders match cards with send request details and a text status badge', async () => {
    renderApp(`/traveler/trips/${tripId}/matches`)

    const list = await screen.findByRole('list', { name: 'Matching send requests' })
    expect(screen.getByRole('heading', { name: 'Matching send requests' })).toBeInTheDocument()
    expect(screen.getByText('Traveler')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Back to traveler' })).toHaveAttribute('href', '/traveler')
    expect(screen.getByRole('article', { name: 'Trip' })).toHaveTextContent(
      'Warszawa, Poland to Kraków, Poland',
    )
    expect(screen.getByText(/Travel window/)).toBeInTheDocument()

    expect(within(list).getAllByText(/Warszawa, Poland to Kraków, Poland/).length).toBeGreaterThan(0)
    expect(within(list).getAllByText('Open')).toHaveLength(2)
    expect(within(list).getByText('Documents')).toBeInTheDocument()
    expect(within(list).getByText('Fragile')).toBeInTheDocument()
    expect(within(list).getByText('2 kg')).toBeInTheDocument()
    expect(within(list).getByText('1.5 kg')).toBeInTheDocument()
    expect(within(list).getByText('20 × 10 × 4 cm')).toBeInTheDocument()
    expect(within(list).getByText('Handle with care.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /contact/i })).not.toBeInTheDocument()
  })

  it('orders match cards by deadline ascending even when the API returns them out of order', async () => {
    renderApp(`/traveler/trips/${tripId}/matches`)

    const list = await screen.findByRole('list', { name: 'Matching send requests' })
    const cards = within(list).getAllByRole('article')
    expect(cards).toHaveLength(2)
    expect(within(cards[0] as HTMLElement).getByText('Documents')).toBeInTheDocument()
    expect(within(cards[0] as HTMLElement).getByText(/Deadline/)).toBeInTheDocument()
    expect(within(cards[1] as HTMLElement).getByText('Fragile')).toBeInTheDocument()
    expect(within(cards[1] as HTMLElement).getByText(/Deadline/)).toBeInTheDocument()
  })

  it('shows a skeleton while the trip and matches load', async () => {
    let resolveTrip: (value: TripResponse) => void = () => {}
    let resolveMatches: (value: SendRequestResponse[]) => void = () => {}
    vi.mocked(getTrip).mockReturnValue(
      new Promise((resolve) => {
        resolveTrip = resolve
      }),
    )
    vi.mocked(listTripMatches).mockReturnValue(
      new Promise((resolve) => {
        resolveMatches = resolve
      }),
    )

    renderApp(`/traveler/trips/${tripId}/matches`)
    expect(await screen.findByText('Loading matching send requests.')).toBeInTheDocument()
    expect(document.querySelector('[aria-busy="true"]')).not.toBeNull()

    resolveTrip(trip)
    resolveMatches([earlierMatch])
    expect(await screen.findByRole('list', { name: 'Matching send requests' })).toBeInTheDocument()
  })

  it('shows a specific empty state with one action back to the traveler dashboard', async () => {
    vi.mocked(listTripMatches).mockResolvedValue([])
    renderApp(`/traveler/trips/${tripId}/matches`)

    expect(await screen.findByRole('heading', { name: 'No matching send requests yet' })).toBeInTheDocument()
    const actions = screen.getAllByRole('link', { name: 'Back to traveler' })
    const primary = actions.find((link) => link.className.includes('bg-accent'))
    expect(primary).toBeDefined()
    expect(primary).toHaveAttribute('href', '/traveler')
    expect(actions.filter((link) => link.className.includes('bg-accent'))).toHaveLength(1)
  })

  it('shows a problem message with retry when matches fail to load', async () => {
    vi.mocked(listTripMatches).mockRejectedValueOnce(
      new ApiRequestError(403, 'trip.not_owner', [{ code: 'trip.not_owner', message: 'raw server sentence' }]),
    )
    vi.mocked(listTripMatches).mockResolvedValueOnce([earlierMatch])
    const user = userEvent.setup()
    renderApp(`/traveler/trips/${tripId}/matches`)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Only the traveler who posted the trip can change it.',
    )
    expect(screen.queryByText('raw server sentence')).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Retry' }))
    expect(await screen.findByRole('list', { name: 'Matching send requests' })).toBeInTheDocument()
    expect(listTripMatches).toHaveBeenCalledTimes(2)
  })

  it('shows a network message with retry when the request cannot reach the service', async () => {
    vi.mocked(getTrip).mockRejectedValueOnce(
      new ApiRequestError(0, 'network', [{ code: 'network', message: '' }]),
    )
    vi.mocked(listTripMatches).mockRejectedValueOnce(
      new ApiRequestError(0, 'network', [{ code: 'network', message: '' }]),
    )
    vi.mocked(getTrip).mockResolvedValueOnce(trip)
    vi.mocked(listTripMatches).mockResolvedValueOnce([earlierMatch])
    const user = userEvent.setup()
    renderApp(`/traveler/trips/${tripId}/matches`)

    expect(await screen.findByRole('alert')).toHaveTextContent('The service could not be reached.')
    await user.click(screen.getByRole('button', { name: 'Retry' }))
    expect(await screen.findByRole('list', { name: 'Matching send requests' })).toBeInTheDocument()
  })

  it('shows a not-found state when the trip id is invalid', async () => {
    vi.mocked(getTrip).mockRejectedValue(
      new ApiRequestError(404, 'trip.not_found', [{ code: 'trip.not_found', message: 'missing' }]),
    )
    vi.mocked(listTripMatches).mockRejectedValue(
      new ApiRequestError(404, 'trip.not_found', [{ code: 'trip.not_found', message: 'missing' }]),
    )
    renderApp('/traveler/trips/not-a-trip/matches')

    expect(await screen.findByRole('heading', { name: 'This trip is not available' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Retry' })).not.toBeInTheDocument()
    const primary = screen
      .getAllByRole('link', { name: 'Back to traveler' })
      .find((link) => link.className.includes('bg-accent'))
    expect(primary).toHaveAttribute('href', '/traveler')
  })
})
