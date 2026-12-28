import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { changeTripStatus, listMyTrips } from '../../api/endpoints.ts'
import { ApiRequestError } from '../../api/errors.ts'
import type { TripResponse } from '../../api/types.ts'
import i18n, { localeStorageKey } from '../../i18n/index.ts'
import { useAuthStore } from '../../stores/authStore.ts'
import { renderApp } from '../../test/renderApp.tsx'

vi.mock('../../api/endpoints.ts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../../api/endpoints.ts')>()
  return {
    ...actual,
    listMyTrips: vi.fn(),
    changeTripStatus: vi.fn(),
  }
})

const activeTrip: TripResponse = {
  id: 'trip-active',
  travelerId: 'user-1',
  fromCity: 'Bakı',
  fromCountry: 'AZ',
  toCity: 'Gəncə',
  toCountry: 'AZ',
  travelDate: '2026-12-30',
  acceptedParcelTypes: ['Documents', 'Fragile'],
  maxWeightKg: 5,
  priceAmount: 20,
  priceCurrency: 'AZN',
  priceNegotiable: false,
  contactChannels: ['WhatsApp', 'Call'],
  notes: 'No liquids.',
  status: 'Active',
  expiresAt: '2027-01-01T20:00:00.000Z',
  travelerPhoneLast4: '5678',
}

const occupiedTrip: TripResponse = {
  ...activeTrip,
  id: 'trip-occupied',
  fromCity: 'Tbilisi',
  fromCountry: 'GE',
  toCity: 'İstanbul',
  toCountry: 'TR',
  priceAmount: null,
  priceCurrency: null,
  priceNegotiable: true,
  notes: null,
  status: 'Occupied',
}

const cancelledTrip: TripResponse = {
  ...activeTrip,
  id: 'trip-cancelled',
  fromCity: 'Warszawa',
  fromCountry: 'PL',
  toCity: 'Kraków',
  toCountry: 'PL',
  status: 'Cancelled',
  notes: null,
}

const expiredTrip: TripResponse = {
  ...activeTrip,
  id: 'trip-expired',
  fromCity: 'Gəncə',
  toCity: 'Bakı',
  travelDate: '2026-12-01',
  expiresAt: '2026-12-03T20:00:00.000Z',
  notes: null,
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

describe('traveler dashboard', () => {
  beforeEach(async () => {
    sessionStorage.clear()
    localStorage.setItem(localeStorageKey, 'en')
    await i18n.changeLanguage('en')
    useAuthStore.setState({ status: 'authenticated', session: sessionFixture(), pendingOtp: null })
    vi.mocked(listMyTrips).mockReset()
    vi.mocked(changeTripStatus).mockReset()
    vi.mocked(listMyTrips).mockResolvedValue([activeTrip, occupiedTrip, cancelledTrip, expiredTrip])
    vi.mocked(changeTripStatus).mockImplementation(async (id, status) => {
      const source = [activeTrip, occupiedTrip, cancelledTrip, expiredTrip].find((trip) => trip.id === id)
      if (!source) {
        throw new Error('missing trip')
      }
      return { ...source, status }
    })
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true })
    installMatchMedia(true)
  })

  it('renders the traveler trip cards with route, details, and status text', async () => {
    renderApp('/traveler')

    expect(await screen.findByRole('heading', { name: 'My trips' })).toBeInTheDocument()
    expect(screen.getByText('Traveler')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Post a trip' })).toHaveClass('bg-accent')
    expect(screen.getByRole('link', { name: 'Post a trip' })).toHaveAttribute('href', '/traveler/trips/new')

    const list = await screen.findByRole('list', { name: 'Your trips' })
    expect(within(list).getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/)).toBeInTheDocument()
    expect(within(list).getAllByText('Active').length).toBeGreaterThan(0)
    expect(within(list).getByText('Occupied')).toBeInTheDocument()
    expect(within(list).getByText('Cancelled')).toBeInTheDocument()
    expect(within(list).getByText('Expired')).toBeInTheDocument()
    expect(within(list).getAllByText(/Documents, Fragile, up to 5 kg/).length).toBeGreaterThan(0)
    expect(within(list).getByText('No liquids.')).toBeInTheDocument()
    expect(within(list).getByText('Negotiable')).toBeInTheDocument()
    expect(within(list).getAllByText(/WhatsApp, Call/).length).toBeGreaterThan(0)
    expect(within(list).getAllByRole('button', { name: 'Mark occupied' })[0]).toBeEnabled()
    expect(within(list).getAllByRole('link', { name: 'View matches' })[0]).toHaveAttribute(
      'href',
      '/traveler/trips/trip-active/matches',
    )
  })

  it('hides status actions on a cancelled trip and disables the toggle when expired', async () => {
    renderApp('/traveler')
    await screen.findByRole('list', { name: 'Your trips' })

    const cancelled = screen.getByText('This trip is cancelled.').closest('article')
    expect(cancelled).not.toBeNull()
    expect(within(cancelled as HTMLElement).queryByRole('button', { name: 'Mark occupied' })).not.toBeInTheDocument()
    expect(within(cancelled as HTMLElement).queryByRole('button', { name: 'Cancel trip' })).not.toBeInTheDocument()

    const expired = screen.getByText('This trip is past its expiry. Senders cannot match it.').closest('article')
    expect(expired).not.toBeNull()
    expect(within(expired as HTMLElement).getByRole('button', { name: 'Mark occupied' })).toBeDisabled()
  })

  it('shows a skeleton while trips load', async () => {
    let resolveTrips: (trips: TripResponse[]) => void = () => {}
    vi.mocked(listMyTrips).mockReturnValue(
      new Promise((resolve) => {
        resolveTrips = resolve
      }),
    )

    renderApp('/traveler')
    expect(await screen.findByText('Loading your trips.')).toBeInTheDocument()
    expect(document.querySelector('[aria-busy="true"]')).not.toBeNull()

    resolveTrips([activeTrip])
    expect(await screen.findByRole('list', { name: 'Your trips' })).toBeInTheDocument()
  })

  it('shows a specific empty state with one primary action', async () => {
    vi.mocked(listMyTrips).mockResolvedValue([])
    renderApp('/traveler')

    expect(await screen.findByRole('heading', { name: 'No trips yet' })).toBeInTheDocument()
    const actions = screen.getAllByRole('link', { name: 'Post a trip' })
    expect(actions).toHaveLength(1)
    expect(actions[0]).toHaveClass('bg-accent')
    expect(actions[0]).toHaveAttribute('href', '/traveler/trips/new')
  })

  it('shows an error with retry when the list fails', async () => {
    vi.mocked(listMyTrips).mockRejectedValueOnce(
      new ApiRequestError(0, 'network', [{ code: 'network', message: '' }]),
    )
    vi.mocked(listMyTrips).mockResolvedValueOnce([activeTrip])
    const user = userEvent.setup()
    renderApp('/traveler')

    expect(await screen.findByRole('alert')).toHaveTextContent('Trips could not be loaded')
    await user.click(screen.getByRole('button', { name: 'Retry' }))
    expect(await screen.findByRole('list', { name: 'Your trips' })).toBeInTheDocument()
    expect(listMyTrips).toHaveBeenCalledTimes(2)
  })

  it('toggles Active and Occupied in one tap', async () => {
    const user = userEvent.setup()
    renderApp('/traveler')
    await screen.findByRole('list', { name: 'Your trips' })

    const activeCard = screen.getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/).closest('article')
    expect(activeCard).not.toBeNull()
    await user.click(within(activeCard as HTMLElement).getByRole('button', { name: 'Mark occupied' }))

    await waitFor(() => {
      expect(changeTripStatus).toHaveBeenCalledWith('trip-active', 'Occupied')
    })
    expect(await within(activeCard as HTMLElement).findByText('Occupied')).toBeInTheDocument()
    expect(within(activeCard as HTMLElement).getByRole('button', { name: 'Mark active' })).toBeInTheDocument()

    await user.click(within(activeCard as HTMLElement).getByRole('button', { name: 'Mark active' }))
    await waitFor(() => {
      expect(changeTripStatus).toHaveBeenCalledWith('trip-active', 'Active')
    })
  })

  it('asks for confirmation before cancelling, including Escape dismiss', async () => {
    const user = userEvent.setup()
    renderApp('/traveler')
    await screen.findByRole('list', { name: 'Your trips' })

    const activeCard = screen.getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/).closest('article')
    await user.click(within(activeCard as HTMLElement).getByRole('button', { name: 'Cancel trip' }))

    const dialog = await screen.findByRole('dialog', { name: 'Cancel this trip?' })
    expect(dialog).toHaveAttribute('data-presentation', 'dialog')
    expect(within(dialog).getByText(/Cancellation is permanent/)).toBeInTheDocument()

    await user.keyboard('{Escape}')
    expect(screen.queryByRole('dialog', { name: 'Cancel this trip?' })).not.toBeInTheDocument()
    expect(changeTripStatus).not.toHaveBeenCalled()

    await user.click(within(activeCard as HTMLElement).getByRole('button', { name: 'Cancel trip' }))
    const confirm = await screen.findByRole('dialog', { name: 'Cancel this trip?' })
    await user.click(within(confirm).getByRole('button', { name: 'Cancel trip' }))

    await waitFor(() => {
      expect(changeTripStatus).toHaveBeenCalledWith('trip-active', 'Cancelled')
    })
    const cancelledCard = (await screen.findByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/)).closest('article')
    expect(cancelledCard).not.toBeNull()
    expect(within(cancelledCard as HTMLElement).getByText('This trip is cancelled.')).toBeInTheDocument()
    expect(within(cancelledCard as HTMLElement).queryByRole('button', { name: 'Cancel trip' })).not.toBeInTheDocument()
  })

  it('uses a bottom sheet for cancel confirmation on phone widths', async () => {
    installMatchMedia(false)
    const user = userEvent.setup()
    renderApp('/traveler')
    await screen.findByRole('list', { name: 'Your trips' })

    const activeCard = screen.getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/).closest('article')
    await user.click(within(activeCard as HTMLElement).getByRole('button', { name: 'Cancel trip' }))

    expect(await screen.findByRole('dialog', { name: 'Cancel this trip?' })).toHaveAttribute(
      'data-presentation',
      'sheet',
    )
  })

  it('shows an inline problem when a status update fails', async () => {
    vi.mocked(changeTripStatus).mockRejectedValue(
      new ApiRequestError(422, 'trip.invalid_status_transition', [
        { code: 'trip.invalid_status_transition', message: 'raw server sentence' },
      ]),
    )
    const user = userEvent.setup()
    renderApp('/traveler')
    await screen.findByRole('list', { name: 'Your trips' })

    const activeCard = screen.getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/).closest('article')
    await user.click(within(activeCard as HTMLElement).getByRole('button', { name: 'Mark occupied' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('That status change is not allowed.')
    expect(screen.queryByText('raw server sentence')).not.toBeInTheDocument()
    expect(within(activeCard as HTMLElement).getByText('Active')).toBeInTheDocument()
  })
})
