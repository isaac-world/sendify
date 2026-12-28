import type { Page } from '@playwright/test'

import { englishCopy } from './helpers/app.ts'
import { registerWithPolishPhone, requestPolishOtp, signOut, submitWrongOtp } from './helpers/auth.ts'
import { uniquePolishPhone } from './helpers/phone.ts'
import { expect, test } from './fixtures.ts'

async function expectRefreshTokenHiddenFromJavaScript(page: Page): Promise<void> {
  const exposed = await page.evaluate(() => ({
    cookie: document.cookie,
    localStorage: JSON.stringify(window.localStorage),
    sessionStorage: JSON.stringify(window.sessionStorage),
  }))

  expect(exposed.cookie).not.toContain('sendify_refresh_token')
  expect(exposed.cookie.toLowerCase()).not.toContain('refreshtoken')
  expect(exposed.localStorage).not.toContain('refreshToken')
  expect(exposed.localStorage).not.toContain('sendify_refresh_token')
  expect(exposed.sessionStorage).not.toContain('refreshToken')
  expect(exposed.sessionStorage).not.toContain('sendify_refresh_token')
  expect(exposed.sessionStorage).not.toContain('sendify.refreshSession')
}

test.describe('registration', () => {
  test('registers a new Polish number and reaches the dashboard', async ({ page }) => {
    const phone = uniquePolishPhone()
    await registerWithPolishPhone(page, phone)
    await expect(page.getByRole('link', { name: 'Traveler dashboard' })).toBeVisible()
    await expect(page.getByRole('link', { name: 'Sender dashboard' })).toBeVisible()
  })

  test('keeps the session after reload through the httpOnly refresh cookie', async ({ page }) => {
    const phone = uniquePolishPhone()
    await registerWithPolishPhone(page, phone)
    await expectRefreshTokenHiddenFromJavaScript(page)

    const cookies = await page.context().cookies()
    const refreshCookie = cookies.find((cookie) => cookie.name === 'sendify_refresh_token')
    expect(refreshCookie).toMatchObject({
      httpOnly: true,
      sameSite: 'Lax',
      path: '/api/v1/auth',
    })
    expect(refreshCookie?.value.length).toBeGreaterThan(0)

    await page.reload()
    await expect(page.getByRole('heading', { name: englishCopy.dashboardHeading })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Account' })).toBeVisible()
    await expectRefreshTokenHiddenFromJavaScript(page)

    await signOut(page)
    await page.goto('/dashboard')
    await expect(page).toHaveURL(/\/login$/)
    await expect(page.getByRole('heading', { name: 'Enter your phone number' })).toBeVisible()

    await page.reload()
    await expect(page).toHaveURL(/\/login$/)
    await expect(page.getByRole('heading', { name: 'Enter your phone number' })).toBeVisible()
    await expect(page.getByRole('heading', { name: englishCopy.dashboardHeading })).toHaveCount(0)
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
