import { fireEvent, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { listMyTrips, postTrip } from '../../api/endpoints.ts'
import { ApiRequestError } from '../../api/errors.ts'
import type { TripResponse } from '../../api/types.ts'
import i18n, { localeStorageKey } from '../../i18n/index.ts'
import { useAuthStore } from '../../stores/authStore.ts'
import { todayInBaku } from '../../trips/dates.ts'
import { renderApp } from '../../test/renderApp.tsx'

vi.mock('../../api/endpoints.ts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../../api/endpoints.ts')>()
  return {
    ...actual,
    postTrip: vi.fn(),
    listMyTrips: vi.fn(),
  }
})

const postedTrip: TripResponse = {
  id: 'trip-1',
  travelerId: 'user-1',
  fromCity: 'Bakı',
  fromCountry: 'AZ',
  toCity: 'Gəncə',
  toCountry: 'AZ',
  travelDate: '2026-12-30',
  acceptedParcelTypes: ['Documents'],
  maxWeightKg: 5,
  priceAmount: 20,
  priceCurrency: 'AZN',
  priceNegotiable: false,
  contactChannels: ['WhatsApp'],
  notes: null,
  status: 'Active',
  expiresAt: '2027-01-01T20:00:00.000Z',
  travelerPhoneLast4: '5678',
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

async function fillRequiredFields(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByRole('combobox', { name: 'Departure city' }), 'Bakı')
  await user.keyboard('{Escape}')
  await user.type(screen.getByRole('combobox', { name: 'Destination city' }), 'Gəncə')
  await user.keyboard('{Escape}')
  fireEvent.change(screen.getByLabelText('Travel date'), { target: { value: '2026-12-30' } })
  await user.click(screen.getByRole('checkbox', { name: 'Documents' }))
  await user.type(screen.getByLabelText('Maximum weight'), '5')
  await user.type(screen.getByLabelText('Amount'), '20')
  await user.click(screen.getByRole('checkbox', { name: 'WhatsApp' }))
}

describe('trip posting form', () => {
  beforeEach(async () => {
    sessionStorage.clear()
    localStorage.setItem(localeStorageKey, 'en')
    await i18n.changeLanguage('en')
    useAuthStore.setState({ status: 'authenticated', session: sessionFixture(), pendingOtp: null })
    vi.mocked(postTrip).mockReset()
    vi.mocked(postTrip).mockResolvedValue(postedTrip)
    vi.mocked(listMyTrips).mockReset()
    vi.mocked(listMyTrips).mockResolvedValue([])
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true })
  })

  it('links from the traveler dashboard to the posting form', async () => {
    const user = userEvent.setup()
    renderApp('/traveler')

    expect(await screen.findByRole('heading', { name: 'No trips yet' })).toBeInTheDocument()
    await user.click(screen.getByRole('link', { name: 'Post a trip' }))
    expect(await screen.findByRole('heading', { name: 'Post a trip' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Post trip' })).toHaveClass('bg-accent')
  })

  it('shows required-field errors before submit', async () => {
    const user = userEvent.setup()
    renderApp('/traveler/trips/new')

    await user.click(await screen.findByRole('button', { name: 'Post trip' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Check the highlighted fields and try again.')
    expect(screen.getByText('Enter a departure city.')).toBeInTheDocument()
    expect(screen.getByText('Enter a destination city.')).toBeInTheDocument()
    expect(screen.getByText('Enter a travel date.')).toBeInTheDocument()
    expect(screen.getByText('Choose at least one parcel type.')).toBeInTheDocument()
    expect(screen.getByText('Enter the maximum weight in kilograms.')).toBeInTheDocument()
    expect(screen.getByText('Enter an asking price.')).toBeInTheDocument()
    expect(screen.getByText('Choose at least one contact channel.')).toBeInTheDocument()
    expect(postTrip).not.toHaveBeenCalled()
  })

  it('suggests Bakı when the traveler types Baku', async () => {
    const user = userEvent.setup()
    renderApp('/traveler/trips/new')

    const fromCity = await screen.findByRole('combobox', { name: 'Departure city' })
    await user.type(fromCity, 'Baku')

    expect(await screen.findByRole('option', { name: 'Bakı (Baku)' })).toBeInTheDocument()
    await user.click(screen.getByRole('option', { name: 'Bakı (Baku)' }))
    expect(fromCity).toHaveValue('Bakı')
  })

  it('sends a priced payload and shows the confirmation card', async () => {
    const user = userEvent.setup()
    renderApp('/traveler/trips/new')
    await screen.findByRole('heading', { name: 'Post a trip' })
    await fillRequiredFields(user)
    await user.click(screen.getByRole('button', { name: 'Post trip' }))

    expect(await screen.findByRole('heading', { name: 'Trip posted' })).toBeInTheDocument()
    expect(screen.getByText(/Bakı, Azerbaijan to Gəncə, Azerbaijan/)).toBeInTheDocument()
    expect(screen.getByText(/Documents, up to 5 kg/)).toBeInTheDocument()
    expect(screen.getByText('WhatsApp')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Post another trip' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Back to traveler' })).toHaveAttribute('href', '/traveler')
    expect(postTrip).toHaveBeenCalledWith({
      fromCity: 'Bakı',
      fromCountry: 'AZ',
      toCity: 'Gəncə',
      toCountry: 'AZ',
      travelDate: '2026-12-30',
      acceptedParcelTypes: ['Documents'],
      maxWeightKg: 5,
      priceAmount: 20,
      priceCurrency: 'AZN',
      priceNegotiable: false,
      contactChannels: ['WhatsApp'],
      notes: null,
      email: null,
    })
  })

  it('sends a negotiable payload with a null amount and currency', async () => {
    vi.mocked(postTrip).mockResolvedValue({
      ...postedTrip,
      priceAmount: null,
      priceCurrency: null,
      priceNegotiable: true,
    })
    const user = userEvent.setup()
    renderApp('/traveler/trips/new')
    await screen.findByRole('heading', { name: 'Post a trip' })
    await user.type(screen.getByRole('combobox', { name: 'Departure city' }), 'Bakı')
    await user.keyboard('{Escape}')
    await user.type(screen.getByRole('combobox', { name: 'Destination city' }), 'Gəncə')
    await user.keyboard('{Escape}')
    fireEvent.change(screen.getByLabelText('Travel date'), { target: { value: '2026-12-30' } })
    await user.click(screen.getByRole('checkbox', { name: 'Documents' }))
    await user.type(screen.getByLabelText('Maximum weight'), '5')
    await user.click(screen.getByRole('checkbox', { name: 'Price is negotiable' }))
    expect(screen.queryByLabelText('Amount')).not.toBeInTheDocument()
    await user.click(screen.getByRole('checkbox', { name: 'WhatsApp' }))
    await user.click(screen.getByRole('button', { name: 'Post trip' }))

    expect(await screen.findByRole('heading', { name: 'Trip posted' })).toBeInTheDocument()
    expect(screen.getByText('Negotiable')).toBeInTheDocument()
    expect(postTrip).toHaveBeenCalledWith(
      expect.objectContaining({
        priceNegotiable: true,
        priceAmount: null,
        priceCurrency: null,
      }),
    )
  })

  it('requires an email address when Email is selected', async () => {
    const user = userEvent.setup()
    renderApp('/traveler/trips/new')
    await screen.findByRole('heading', { name: 'Post a trip' })
    await fillRequiredFields(user)
    await user.click(screen.getByRole('checkbox', { name: 'Email' }))
    expect(screen.getByRole('textbox', { name: 'Email' })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Post trip' }))

    expect(await screen.findByText('Enter an email address.')).toBeInTheDocument()
    expect(postTrip).not.toHaveBeenCalled()
  })

  it('renders an API problem on the matching field', async () => {
    vi.mocked(postTrip).mockRejectedValue(
      new ApiRequestError(400, 'trip.travel_date_in_past', [
        { code: 'trip.travel_date_in_past', message: 'raw server sentence' },
      ]),
    )
    const user = userEvent.setup()
    renderApp('/traveler/trips/new')
    await screen.findByRole('heading', { name: 'Post a trip' })
    await fillRequiredFields(user)
    await user.click(screen.getByRole('button', { name: 'Post trip' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Check the highlighted fields and try again.')
    expect(screen.getByText('The travel date cannot be in the past.')).toBeInTheDocument()
    expect(screen.queryByText('raw server sentence')).not.toBeInTheDocument()
  })

  it('keeps today in Asia/Baku as the minimum travel date', async () => {
    renderApp('/traveler/trips/new')
    expect(await screen.findByLabelText('Travel date')).toHaveAttribute('min', todayInBaku())
  })
})
