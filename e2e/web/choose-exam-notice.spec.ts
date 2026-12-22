import { expect, test } from '@playwright/test'
import { signIn } from './support/auth'

test('chooses an exam notice and changes it later', async ({ page }) => {
  await signIn(page)
  await expect(page.getByRole('heading', { name: 'Qual prova você quer fazer?' })).toBeVisible()

  await page.getByRole('link', { name: 'Ver editais' }).click()
  await page.getByRole('link', { name: /Exemplo: Técnico Administrativo/ }).click()
  await expect(page.getByRole('heading', { name: 'Exemplo: Técnico Administrativo' })).toBeVisible()
  await expect(page.getByText('Prova: 14/06/2027')).toBeVisible()
  await expect(
    page.getByRole('region', { name: 'Língua Portuguesa' }).getByText('25% da prova · 20 questões'),
  ).toBeVisible()

  await page.getByRole('button', { name: 'Estudar este edital' }).click()
  await expect(page.getByText('Você está estudando este edital')).toBeVisible()

  await page.getByRole('link', { name: 'Passway' }).click()
  await expect(page.getByRole('heading', { name: 'Exemplo: Técnico Administrativo' })).toBeVisible()
  await expect(page.getByText('Prova: 14/06/2027')).toBeVisible()

  await page.getByRole('link', { name: 'Trocar de edital' }).click()
  await page.getByRole('link', { name: /Exemplo: Analista Judiciário/ }).click()
  await page.getByRole('button', { name: 'Estudar este edital' }).click()
  await expect(page.getByText('Você está estudando este edital')).toBeVisible()
  await page.getByRole('link', { name: 'Passway' }).click()

  await expect(page.getByRole('heading', { name: 'Exemplo: Analista Judiciário' })).toBeVisible()
  await expect(page.getByText('Prova: Data a definir')).toBeVisible()
})

test('unknown exam notice is explained', async ({ page }) => {
  await signIn(page)

  await page.goto('/exam-notices/nao-existe')

  await expect(page.getByRole('heading', { name: 'Não achamos este edital' })).toBeVisible()
})

test('api failure is not mistaken for having no exam notice', async ({ page }) => {
  await signIn(page)
  await expect(page.getByRole('heading', { name: 'Qual prova você quer fazer?' })).toBeVisible()
  await page.route('**/api/study-goal', (route) => route.abort())
  await page.reload()

  // A failed request is retried twice before the error shows.
  await expect(page.getByRole('heading', { name: 'Algo não funcionou por aqui' })).toBeVisible({
    timeout: 15_000,
  })
  await page.unroute('**/api/study-goal')
  await page.getByRole('button', { name: 'Tentar de novo' }).click()
  await expect(page.getByRole('heading', { name: 'Qual prova você quer fazer?' })).toBeVisible()
})
