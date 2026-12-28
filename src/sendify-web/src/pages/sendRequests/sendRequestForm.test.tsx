import { fireEvent, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { listMySendRequests, postSendRequest } from '../../api/endpoints.ts'
import { ApiRequestError } from '../../api/errors.ts'
import type { SendRequestResponse } from '../../api/types.ts'
import i18n, { localeStorageKey } from '../../i18n/index.ts'
import { useAuthStore } from '../../stores/authStore.ts'
import { todayInBaku } from '../../trips/dates.ts'
import { renderApp } from '../../test/renderApp.tsx'

vi.mock('../../api/endpoints.ts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../../api/endpoints.ts')>()
  return {
    ...actual,
    postSendRequest: vi.fn(),
    listMySendRequests: vi.fn(),
  }
})

const postedRequest: SendRequestResponse = {
  id: 'request-1',
  senderId: 'user-1',
  fromCity: 'Bakı',
  fromCountry: 'AZ',
  toCity: 'Gəncə',
  toCountry: 'AZ',
  deadline: '2026-12-30',
  parcelType: 'Documents',
  weightKg: 2,
  lengthCm: null,
  widthCm: null,
  heightCm: null,
  notes: null,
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

async function fillRequiredFields(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByRole('combobox', { name: 'Origin city' }), 'Bakı')
  await user.keyboard('{Escape}')
  await user.type(screen.getByRole('combobox', { name: 'Destination city' }), 'Gəncə')
  await user.keyboard('{Escape}')
  fireEvent.change(screen.getByLabelText('Deadline'), { target: { value: '2026-12-30' } })
  await user.click(screen.getByRole('radio', { name: 'Documents' }))
  await user.type(screen.getByLabelText('Weight'), '2')
}

describe('send request form', () => {
  beforeEach(async () => {
    sessionStorage.clear()
    localStorage.setItem(localeStorageKey, 'en')
    await i18n.changeLanguage('en')
    useAuthStore.setState({ status: 'authenticated', session: sessionFixture(), pendingOtp: null })
    vi.mocked(postSendRequest).mockReset()
    vi.mocked(listMySendRequests).mockReset()
    vi.mocked(postSendRequest).mockResolvedValue(postedRequest)
    vi.mocked(listMySendRequests).mockResolvedValue([postedRequest])
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true })
  })

  it('links from the sender dashboard to the posting form', async () => {
    const user = userEvent.setup()
    renderApp('/sender')

    await user.click(await screen.findByRole('link', { name: 'Post a send request' }))
    expect(await screen.findByRole('heading', { name: 'Post a send request' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Post send request' })).toHaveClass('bg-accent')
  })

  it('shows required-field errors before submit', async () => {
    const user = userEvent.setup()
    renderApp('/sender/requests/new')

    await user.click(await screen.findByRole('button', { name: 'Post send request' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Check the highlighted fields and try again.')
    expect(screen.getByText('Enter an origin city.')).toBeInTheDocument()
    expect(screen.getByText('Enter a destination city.')).toBeInTheDocument()
    expect(screen.getByText('Enter a deadline.')).toBeInTheDocument()
    expect(screen.getByText('Choose a parcel type.')).toBeInTheDocument()
    expect(screen.getByText('Enter the parcel weight in kilograms.')).toBeInTheDocument()
    expect(postSendRequest).not.toHaveBeenCalled()
  })

  it('suggests Bakı when the sender types Baku', async () => {
    const user = userEvent.setup()
    renderApp('/sender/requests/new')

    const fromCity = await screen.findByRole('combobox', { name: 'Origin city' })
    await user.type(fromCity, 'Baku')

    expect(await screen.findByRole('option', { name: 'Bakı (Baku)' })).toBeInTheDocument()
    await user.click(screen.getByRole('option', { name: 'Bakı (Baku)' }))
    expect(fromCity).toHaveValue('Bakı')
  })

  it('sends the payload and returns to the sender page with a confirmation', async () => {
    const user = userEvent.setup()
    renderApp('/sender/requests/new')
    await screen.findByRole('heading', { name: 'Post a send request' })
    await fillRequiredFields(user)
    await user.type(screen.getByLabelText('Length'), '20')
    await user.type(screen.getByLabelText('Width'), '10')
    await user.type(screen.getByLabelText('Height'), '4')
    await user.type(screen.getByLabelText('Notes'), 'Handle with care')
    await user.click(screen.getByRole('button', { name: 'Post send request' }))

    expect(await screen.findByRole('heading', { name: 'My send requests' })).toBeInTheDocument()
    expect(screen.getByRole('status')).toHaveTextContent(
      'Send request posted. Travelers on the same route can match it.',
    )
    expect(postSendRequest).toHaveBeenCalledWith({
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
      notes: 'Handle with care',
    })
  })

  it('requires every dimension when one side is entered', async () => {
    const user = userEvent.setup()
    renderApp('/sender/requests/new')
    await screen.findByRole('heading', { name: 'Post a send request' })
    await fillRequiredFields(user)
    await user.type(screen.getByLabelText('Length'), '20')
    await user.click(screen.getByRole('button', { name: 'Post send request' }))

    expect(
      await screen.findByText('Enter length, width, and height greater than 0, or leave all three blank.'),
    ).toBeInTheDocument()
    expect(postSendRequest).not.toHaveBeenCalled()
  })

  it('renders an API problem on the matching field', async () => {
    vi.mocked(postSendRequest).mockRejectedValue(
      new ApiRequestError(400, 'send_request.deadline_in_past', [
        { code: 'send_request.deadline_in_past', message: 'raw server sentence' },
      ]),
    )
    const user = userEvent.setup()
    renderApp('/sender/requests/new')
    await screen.findByRole('heading', { name: 'Post a send request' })
    await fillRequiredFields(user)
    await user.click(screen.getByRole('button', { name: 'Post send request' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Check the highlighted fields and try again.')
    expect(screen.getByText('The deadline cannot be in the past.')).toBeInTheDocument()
    expect(screen.queryByText('raw server sentence')).not.toBeInTheDocument()
  })

  it('keeps today in Asia/Baku as the minimum deadline', async () => {
    renderApp('/sender/requests/new')
    expect(await screen.findByLabelText('Deadline')).toHaveAttribute('min', todayInBaku())
  })

  it('blocks submit while offline', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: false })
    const user = userEvent.setup()
    renderApp('/sender/requests/new')
    await screen.findByRole('heading', { name: 'Post a send request' })
    await fillRequiredFields(user)
    await user.click(screen.getByRole('button', { name: 'Post send request' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'You appear to be offline. Reconnect and try again.',
    )
    expect(postSendRequest).not.toHaveBeenCalled()
  })

  it('disables the form while the request is posting', async () => {
    let resolvePost: ((value: SendRequestResponse) => void) | undefined
    vi.mocked(postSendRequest).mockImplementation(
      () =>
        new Promise((resolve) => {
          resolvePost = resolve
        }),
    )
    const user = userEvent.setup()
    renderApp('/sender/requests/new')
    await screen.findByRole('heading', { name: 'Post a send request' })
    await fillRequiredFields(user)
    await user.click(screen.getByRole('button', { name: 'Post send request' }))

    expect(await screen.findByRole('button', { name: 'Posting send request' })).toBeDisabled()
    expect(screen.getByLabelText('Weight')).toBeDisabled()
    resolvePost?.(postedRequest)
    expect(await screen.findByRole('heading', { name: 'My send requests' })).toBeInTheDocument()
  })
})
