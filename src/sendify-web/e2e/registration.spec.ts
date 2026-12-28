import { englishCopy } from './helpers/app.ts'
import { registerWithPolishPhone, requestPolishOtp, submitWrongOtp } from './helpers/auth.ts'
import { uniquePolishPhone } from './helpers/phone.ts'
import { expect, test } from './fixtures.ts'

test.describe('registration', () => {
  test('registers a new Polish number and reaches the dashboard', async ({ page }) => {
    const phone = uniquePolishPhone()
    await registerWithPolishPhone(page, phone)
    await expect(page.getByRole('link', { name: 'Traveler dashboard' })).toBeVisible()
    await expect(page.getByRole('link', { name: 'Sender dashboard' })).toBeVisible()
  })

  test('rejects a wrong OTP and stays on verification', async ({ page }) => {
    const phone = uniquePolishPhone()
    const cursor = await requestPolishOtp(page, phone)
    await submitWrongOtp(page, phone, cursor)

    await expect(page.getByRole('alert')).toHaveText(englishCopy.incorrectOtp)
    await expect(page).toHaveURL(/\/login\/verify$/)
    await expect(page.getByRole('heading', { name: englishCopy.otpHeading })).toBeVisible()
    await expect(page.getByRole('heading', { name: englishCopy.dashboardHeading })).toHaveCount(0)
  })
})
