import { expect, type Page, type Response } from '@playwright/test'

import { listingCopy, matchCard } from './listings.ts'
import type { PolishPhone } from './phone.ts'

const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

type ContactEventPayload = {
  id: string
  channel: string
  deeplink: string
}

export async function contactTravelerOnWhatsApp(page: Page, tripNote: string, traveler: PolishPhone): Promise<void> {
  const card = matchCard(page, tripNote)
  await expect(card).toHaveCount(1)
  await expect(card).toContainText(`Number ending ${traveler.last4}`)
  await expect(card.getByRole('button', { name: listingCopy.contact })).toBeVisible()

  const responsePromise = page.waitForResponse(isContactEventPost, { timeout: 20_000 })
  await card.getByRole('button', { name: listingCopy.contact }).click()

  const dialog = page.getByRole('dialog', { name: listingCopy.contactDialog })
  await expect(dialog.getByRole('button', { name: listingCopy.sms })).toBeVisible()
  await expect(dialog.getByRole('button', { name: listingCopy.whatsApp })).toBeVisible()
  await dialog.getByRole('button', { name: listingCopy.whatsApp }).click()

  const response = await responsePromise
  const event = await readContactEvent(response)
  const deeplink = `https://wa.me/${traveler.e164.slice(1)}`
  expect(event.channel).toBe('WhatsApp')
  expect(event.id).toMatch(guidPattern)
  expect(event.deeplink).toBe(deeplink)

  await expect(dialog.getByRole('status')).toHaveText(listingCopy.openedWhatsApp)
  await expect(dialog.getByRole('link', { name: listingCopy.openWhatsApp })).toHaveAttribute('href', deeplink)
  await expect(page).toHaveURL(/\/sender\/requests\/[^/]+\/matches$/)
}

function isContactEventPost(response: Response): boolean {
  return response.request().method() === 'POST' && new URL(response.url()).pathname.endsWith('/api/v1/contact-events')
}

async function readContactEvent(response: Response): Promise<ContactEventPayload> {
  const raw = await response.text()
  expect(response.status(), raw).toBe(201)
  const payload: unknown = JSON.parse(raw)
  if (!isContactEventPayload(payload)) {
    throw new Error(`Contact event response did not include id, channel, and deeplink: ${raw}`)
  }

  return payload
}

function isContactEventPayload(value: unknown): value is ContactEventPayload {
  if (!value || typeof value !== 'object') {
    return false
  }

  const record = value as Record<string, unknown>
  return typeof record.id === 'string' && typeof record.channel === 'string' && typeof record.deeplink === 'string'
}
