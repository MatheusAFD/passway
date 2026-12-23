import { type Page, expect } from '@playwright/test'

export async function openAccountMenu(page: Page) {
  const menu = page.getByRole('menu', { name: 'Sua conta' })
  await expect(async () => {
    if (!(await menu.isVisible())) {
      await page.getByRole('button', { name: 'Sua conta' }).click({ timeout: 1000 })
    }
    await expect(menu).toBeVisible({ timeout: 1000 })
  }).toPass()
  return menu
}
