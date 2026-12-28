import { expect, type Page } from '@playwright/test'

import { englishCopy, openPhoneEntry } from './app.ts'
import { otpLogCursor, readDevelopmentOtp } from './otp.ts'
import { uniquePolishPhone, unusedOtp, type PolishPhone } from './phone.ts'

export async function requestPolishOtp(page: Page, phone: PolishPhone): Promise<number> {
  await openPhoneEntry(page)
  await page.getByLabel(englishCopy.countryLabel).selectOption('PL')
  await page.getByLabel(englishCopy.phoneLabel).fill(phone.nationalNumber)
  const cursor = otpLogCursor()
  await page.getByRole('button', { name: englishCopy.sendCode }).click()
  await expect(page.getByRole('heading', { name: englishCopy.otpHeading })).toBeVisible()
  await expect(page.getByText(`Code sent to the number ending ${phone.last4}.`)).toBeVisible()
  return cursor
}

export async function submitOtp(page: Page, code: string): Promise<void> {
  await page.getByLabel(englishCopy.otpLabel).fill(code)
  await page.getByRole('button', { name: englishCopy.verify }).click()
}

export async function expectDashboard(page: Page): Promise<void> {
  await expect(page).toHaveURL(/\/dashboard$/)
  await expect(page.getByRole('heading', { name: englishCopy.dashboardHeading })).toBeVisible()
}

/** Register or sign in with a Polish number. Issue #80 can reuse this helper. */
export async function registerWithPolishPhone(page: Page, phone: PolishPhone = uniquePolishPhone()): Promise<PolishPhone> {
  const cursor = await requestPolishOtp(page, phone)
  const code = await readDevelopmentOtp(phone.last4, { afterByte: cursor })
  await submitOtp(page, code)
  await expectDashboard(page)
  return phone
}

export async function submitWrongOtp(page: Page, phone: PolishPhone, afterByte: number): Promise<void> {
  const actual = await readDevelopmentOtp(phone.last4, { afterByte })
  await submitOtp(page, unusedOtp(actual))
}

export async function signOut(page: Page): Promise<void> {
  await page.getByRole('button', { name: 'Account' }).click()
  await page.getByRole('menuitem', { name: 'Sign out' }).click()
  await expect(page.getByRole('link', { name: 'Sign in' })).toBeVisible()
}
