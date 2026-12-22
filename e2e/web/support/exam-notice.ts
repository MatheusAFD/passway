import { type Page, expect } from '@playwright/test'

export async function chooseExamNotice(page: Page, name: RegExp) {
  await page.goto('/exam-notices')
  await page.getByRole('link', { name }).click()
  await page.getByRole('button', { name: 'Estudar este edital' }).click()
  await expect(page.getByText('Você está estudando este edital')).toBeVisible()
}
