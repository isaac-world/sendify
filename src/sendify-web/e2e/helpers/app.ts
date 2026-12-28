import { expect, type Page } from '@playwright/test'

export const englishCopy = {
  homeHeading: 'Send a parcel with someone who is already traveling.',
  signIn: 'Continue with your phone number',
  countryLabel: 'Country code',
  phoneLabel: 'Phone number',
  sendCode: 'Send code',
  otpHeading: 'Enter the code',
  otpLabel: 'Verification code',
  verify: 'Verify',
  dashboardHeading: 'Dashboard',
  incorrectOtp: 'That code is not correct.',
} as const

export async function openEnglishApp(page: Page): Promise<void> {
  await page.goto('/')
  await expect(page.getByRole('heading', { name: englishCopy.homeHeading })).toBeVisible()
  await expect(page.locator('html')).toHaveAttribute('lang', 'en')
}

export async function openPhoneEntry(page: Page): Promise<void> {
  await openEnglishApp(page)
  await page.getByRole('link', { name: englishCopy.signIn }).click()
  await expect(page.getByRole('heading', { name: 'Enter your phone number' })).toBeVisible()
}
