import { registerWithPolishPhone } from './helpers/auth.ts'
import { contactTravelerOnWhatsApp } from './helpers/contact.ts'
import {
  listingCopy,
  matchingBakuRoute,
  openRequestMatches,
  postActiveTrip,
  postMatchingSendRequest,
  uniqueListingNote,
} from './helpers/listings.ts'
import { uniquePolishPhone } from './helpers/phone.ts'
import { openSenderContext } from './helpers/session.ts'
import { expect, test } from './fixtures.ts'

test.describe('sender contact flow', () => {
  test('records a contact event when the sender chooses WhatsApp', async ({ page, browser }) => {
    test.setTimeout(120_000)

    const travelerPhone = uniquePolishPhone()
    const route = matchingBakuRoute()
    const tripNote = uniqueListingNote('trip')
    const requestNote = uniqueListingNote('request')

    await test.step('traveler posts an active trip', async () => {
      await registerWithPolishPhone(page, travelerPhone)
      await postActiveTrip(page, route, tripNote)
    })

    const sender = await openSenderContext(browser)
    try {
      await test.step('sender posts a matching request', async () => {
        await registerWithPolishPhone(sender.page, uniquePolishPhone())
        await postMatchingSendRequest(sender.page, route, requestNote)
      })

      await test.step('sender opens the match and contacts the traveler', async () => {
        await openRequestMatches(sender.page, requestNote)
        await contactTravelerOnWhatsApp(sender.page, tripNote, travelerPhone)
      })
    } finally {
      await sender.context.close()
    }

    await expect(page.getByRole('heading', { name: listingCopy.tripPosted })).toBeVisible()
  })
})
