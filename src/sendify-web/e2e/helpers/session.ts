import type { Browser, BrowserContext, Page } from '@playwright/test'

/** English copy and a stub window.open so a contact deeplink does not leave the page. */
export async function prepareEnglishPage(page: Page): Promise<void> {
  await page.addInitScript(() => {
    window.localStorage.setItem('sendify.locale', 'en')
    window.open = () => ({ closed: false }) as Window
  })
}

/**
 * A second signed-in browser, isolated from the traveler.
 * External contact hosts are aborted so Chromium never follows a deeplink.
 */
export async function openSenderContext(browser: Browser): Promise<{ context: BrowserContext; page: Page }> {
  const context = await browser.newContext({ locale: 'en-US' })
  await context.route(
    (url) => url.hostname === 'wa.me' || url.hostname === 't.me',
    async (route) => {
      await route.abort()
    },
  )
  const page = await context.newPage()
  await prepareEnglishPage(page)
  return { context, page }
}
