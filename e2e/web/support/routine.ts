import { type Page, expect } from '@playwright/test'

export const weekDays = ['Domingo', 'Segunda', 'Terça', 'Quarta', 'Quinta', 'Sexta', 'Sábado']

export async function addWholeWeek(page: Page) {
  const availability = page.getByRole('region', { name: 'Quando você consegue estudar?' })
  for (const day of weekDays) await availability.getByRole('checkbox', { name: day }).check()
  await availability.getByLabel('Das').fill('00:00')
  await availability.getByLabel('Às').fill('23:59')
  await availability.getByRole('button', { name: 'Adicionar horário' }).click()
  await expect(availability.getByText('00:00 às 23:59')).toHaveCount(7)
}

export async function planWholeWeek(page: Page) {
  await page.goto('/study-plan/routine')
  await addWholeWeek(page)
  await page.getByRole('button', { name: 'Montar minha semana' }).click()
  await expect(page.getByRole('heading', { name: 'Sua semana' })).toBeVisible()
}
