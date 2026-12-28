import { test as base, expect } from '@playwright/test'

export const test = base.extend({
  page: async ({ page }, provide) => {
    await page.addInitScript(() => {
      window.localStorage.setItem('sendify.locale', 'en')
    })
    await provide(page)
  },
})

export { expect }
