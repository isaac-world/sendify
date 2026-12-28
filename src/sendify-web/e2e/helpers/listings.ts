import { randomUUID } from 'node:crypto'

import { expect, type Page } from '@playwright/test'

import { futureBakuDate } from './dates.ts'

export function uniqueRouteCities(): { fromCity: string; toCity: string } {
  const token = randomUUID().replaceAll('-', '').slice(0, 12)
  return {
    fromCity: `E2eFrom${token}`,
    toCity: `E2eTo${token}`,
  }
}

export const listingCopy = {
  travelerDashboard: 'Traveler dashboard',
  senderDashboard: 'Sender dashboard',
  myTrips: 'My trips',
  myRequests: 'My send requests',
  postTripLink: 'Post a trip',
  postTripHeading: 'Post a trip',
  tripPosted: 'Trip posted',
  departureCity: 'Departure city',
  destinationCity: 'Destination city',
  departureCountry: 'Departure country',
  destinationCountry: 'Destination country',
  travelDate: 'Travel date',
  documents: 'Documents',
  maxWeight: 'Maximum weight',
  priceNegotiable: 'Price is negotiable',
  whatsApp: 'WhatsApp',
  sms: 'SMS',
  notes: 'Notes',
  postTrip: 'Post trip',
  postRequestLink: 'Post a send request',
  postRequestHeading: 'Post a send request',
  originCity: 'Origin city',
  originCountry: 'Origin country',
  deadline: 'Deadline',
  weight: 'Weight',
  postRequest: 'Post send request',
  requestPosted: 'Send request posted. Travelers on the same route can match it.',
  requestList: 'Your send requests',
  viewMatches: 'View matches',
  matchesHeading: 'Matching travelers',
  matchesLoadError: 'Matching travelers could not be loaded',
  matchesEmpty: 'No matching travelers yet',
  matchList: 'Matching travelers',
  contact: 'Contact',
  contactDialog: 'Contact traveler',
  openedWhatsApp: 'If the app did not open, use Open WhatsApp.',
  openWhatsApp: 'Open WhatsApp',
} as const

export type MatchingRoute = {
  fromCity: string
  toCity: string
  country: string
  date: string
  tripWeightKg: string
  requestWeightKg: string
}

/** A route used by only this run, on a shared future date, with the parcel inside the trip capacity. */
export function matchingRoute(): MatchingRoute {
  const cities = uniqueRouteCities()
  return {
    fromCity: cities.fromCity,
    toCity: cities.toCity,
    country: 'AZ',
    date: futureBakuDate(14),
    tripWeightKg: '5',
    requestWeightKg: '2',
  }
}

export function uniqueListingNote(kind: 'trip' | 'request'): string {
  return `e2e-${kind}-${randomUUID()}`
}

export async function postActiveTrip(page: Page, route: MatchingRoute, note: string): Promise<void> {
  await page.getByRole('link', { name: listingCopy.travelerDashboard }).click()
  await expect(page.getByRole('heading', { name: listingCopy.myTrips })).toBeVisible()
  await page.getByRole('link', { name: listingCopy.postTripLink }).click()
  await expect(page.getByRole('heading', { name: listingCopy.postTripHeading })).toBeVisible()

  await fillCity(page, listingCopy.departureCity, route.fromCity)
  await page.getByLabel(listingCopy.departureCountry).selectOption(route.country)
  await fillCity(page, listingCopy.destinationCity, route.toCity)
  await page.getByLabel(listingCopy.destinationCountry).selectOption(route.country)
  await page.getByLabel(listingCopy.travelDate).fill(route.date)
  await expect(page.getByLabel(listingCopy.travelDate)).toHaveValue(route.date)
  await page.getByRole('checkbox', { name: listingCopy.documents }).check()
  await page.getByLabel(listingCopy.maxWeight).fill(route.tripWeightKg)
  await page.getByRole('checkbox', { name: listingCopy.priceNegotiable }).check()
  await page.getByRole('checkbox', { name: listingCopy.whatsApp }).check()
  await page.getByRole('checkbox', { name: listingCopy.sms }).check()
  await page.getByLabel(listingCopy.notes).fill(note)

  await page.getByRole('button', { name: listingCopy.postTrip }).click()
  await expect(page.getByRole('heading', { name: listingCopy.tripPosted })).toBeVisible({ timeout: 20_000 })
  await expect(page.getByText(note)).toBeVisible()
  await expect(page.getByText(new RegExp(`${route.fromCity}, Azerbaijan to ${route.toCity}, Azerbaijan`, 'i'))).toBeVisible()
}

export async function postMatchingSendRequest(page: Page, route: MatchingRoute, note: string): Promise<void> {
  await page.getByRole('link', { name: listingCopy.senderDashboard }).click()
  await expect(page.getByRole('heading', { name: listingCopy.myRequests })).toBeVisible()
  await page.getByRole('link', { name: listingCopy.postRequestLink }).click()
  await expect(page.getByRole('heading', { name: listingCopy.postRequestHeading })).toBeVisible()

  await fillCity(page, listingCopy.originCity, route.fromCity)
  await page.getByLabel(listingCopy.originCountry).selectOption(route.country)
  await fillCity(page, listingCopy.destinationCity, route.toCity)
  await page.getByLabel(listingCopy.destinationCountry).selectOption(route.country)
  await page.getByLabel(listingCopy.deadline).fill(route.date)
  await expect(page.getByLabel(listingCopy.deadline)).toHaveValue(route.date)
  await page.getByRole('radio', { name: listingCopy.documents }).check()
  await page.getByLabel(listingCopy.weight).fill(route.requestWeightKg)
  await page.getByLabel(listingCopy.notes).fill(note)

  await page.getByRole('button', { name: listingCopy.postRequest }).click()
  await expect(page).toHaveURL(/\/sender$/, { timeout: 20_000 })
  await expect(page.getByText(listingCopy.requestPosted)).toBeVisible()
  const card = requestCard(page, note)
  await expect(card).toBeVisible()
  await expect(card).toContainText(new RegExp(`${route.fromCity}, Azerbaijan to ${route.toCity}, Azerbaijan`, 'i'))
}

export async function openRequestMatches(page: Page, requestNote: string): Promise<void> {
  await requestCard(page, requestNote).getByRole('link', { name: listingCopy.viewMatches }).click()
  await expect(page).toHaveURL(/\/sender\/requests\/[^/]+\/matches$/)
  await expect(page.getByRole('heading', { name: listingCopy.matchesHeading })).toBeVisible()
  const list = page.getByRole('list', { name: listingCopy.matchList })
  const empty = page.getByRole('heading', { name: listingCopy.matchesEmpty })
  const error = page.getByRole('heading', { name: listingCopy.matchesLoadError })
  await expect(list.or(empty).or(error)).toBeVisible({ timeout: 20_000 })
  await expect(error).toHaveCount(0)
}

export function matchCard(page: Page, tripNote: string) {
  return page.getByRole('list', { name: listingCopy.matchList }).getByRole('article').filter({ hasText: tripNote })
}

function requestCard(page: Page, requestNote: string) {
  return page.getByRole('list', { name: listingCopy.requestList }).getByRole('article').filter({ hasText: requestNote })
}

async function fillCity(page: Page, name: string, city: string): Promise<void> {
  const field = page.getByRole('combobox', { name })
  await field.fill(city)
  await field.press('Escape')
  await expect(field).toHaveValue(city)
}
