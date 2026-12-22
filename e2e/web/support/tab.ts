import type { Page } from '@playwright/test'

export async function returnToTab(page: Page) {
  await page.evaluate(() =>
    document.dispatchEvent(new Event('visibilitychange', { bubbles: true })),
  )
}
