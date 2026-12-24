import { expect, test } from '@playwright/test'
import { signIn } from './support/auth'
import { chooseExamNotice } from './support/exam-notice'
import { planWholeWeek } from './support/routine'

test('studies for two exam notices and stops one of them', async ({ page }) => {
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
  await expect(page.getByRole('combobox', { name: 'Prioridade no plano' })).toBeHidden()

  await page.getByRole('link', { name: 'Passway' }).click()
  const technician = page.getByRole('link', { name: /Exemplo: Técnico Administrativo/ })
  const analyst = page.getByRole('link', { name: /Exemplo: Analista Judiciário/ })
  const goals = page.getByRole('region', { name: /^Suas? provas?$/ })
  await expect(technician).toBeVisible()

  await goals.getByRole('link', { name: 'Adicionar' }).click()
  await expect(technician.getByText('Estudando')).toBeVisible()
  await analyst.click()
  await expect(page.getByText(/assuntos novos, \d+ já estão no seu plano/)).toBeVisible()
  await page.getByRole('button', { name: 'Estudar este edital' }).click()
  await page.getByRole('combobox', { name: 'Prioridade no plano' }).click()
  await page.getByRole('option', { name: 'Alta' }).click()
  await expect(page.getByRole('combobox', { name: 'Prioridade no plano' })).toHaveText('Alta')

  await page.getByRole('link', { name: 'Passway' }).click()
  await expect(goals.getByRole('listitem')).toHaveCount(2)
  await expect(analyst.getByText('Data a definir')).toBeVisible()

  await technician.click()
  await page.getByRole('button', { name: 'Parar de estudar' }).click()
  await expect(page.getByRole('button', { name: 'Estudar este edital' })).toBeVisible()
  await page.getByRole('link', { name: 'Passway' }).click()
  await expect(goals.getByRole('listitem')).toHaveCount(1)
  await expect(analyst).toBeVisible()
})

test('says which exam notices each topic serves', async ({ page }) => {
  const technician = 'Exemplo: Técnico Administrativo'
  const analyst = 'Exemplo: Analista Judiciário'
  const both = new RegExp(`^Serve para (${technician} e ${analyst}|${analyst} e ${technician})$`)
  const served = page.getByText(/^Serve para /)
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await planWholeWeek(page)
  await expect(page.getByRole('button', { name: /^Estudar: / }).first()).toBeVisible()
  await expect(served).toHaveCount(0)

  await chooseExamNotice(page, /Exemplo: Analista Judiciário/)
  await expect(page.getByText('6 de 16 assuntos servem para outra prova sua')).toBeVisible()

  await page.goto('/study-plan')
  await expect(page.getByText('Serve para 2 provas').first()).toBeVisible()
  await page.goto('/practice')
  const portuguese = page.getByRole('region', { name: 'Língua Portuguesa' })
  await portuguese.getByRole('button', { name: 'Língua Portuguesa' }).click()
  const topic = (name: string) => portuguese.getByRole('listitem').filter({ hasText: name })
  await expect(topic('Crase').getByText(both)).toBeVisible()
  await expect(topic('Pontuação').getByText(`Serve para ${technician}`)).toBeVisible()

  await page.goto('/dashboard')
  const today = page.getByRole('region', { name: 'Sessões de hoje' })
  await expect(today.getByText(/^Serve para /).first()).toBeVisible()
  await today
    .getByRole('button', { name: /^Estudar: / })
    .first()
    .click()
  await expect(page).toHaveURL(/\/study-plan\/sessions\//)
  await expect(today).toBeHidden()
  await expect(served).toBeVisible()
})

test('unknown exam notice is explained', async ({ page }) => {
  await signIn(page)

  await page.goto('/exam-notices/nao-existe')

  await expect(page.getByRole('heading', { name: 'Não achamos este edital' })).toBeVisible()
})

test('api failure is not mistaken for having no exam notice', async ({ page }) => {
  await signIn(page)
  await expect(page.getByRole('heading', { name: 'Qual prova você quer fazer?' })).toBeVisible()
  await page.route('**/api/study-goals', (route) => route.abort())
  await page.reload()

  await expect(page.getByRole('heading', { name: 'Algo não funcionou por aqui' })).toBeVisible({
    timeout: 15_000,
  })
  await page.unroute('**/api/study-goals')
  await page.getByRole('button', { name: 'Tentar de novo' }).click()
  await expect(page.getByRole('heading', { name: 'Qual prova você quer fazer?' })).toBeVisible()
})

test('opens and closes what a subject covers', async ({ page }) => {
  await signIn(page)
  await page.goto('/exam-notices/exemplo-tecnico-administrativo')
  const subject = page.getByRole('region', { name: 'Língua Portuguesa' })
  const items = subject.getByRole('listitem')
  await expect(items).toHaveCount(0)

  await expect(async () => {
    await subject.getByRole('button', { expanded: false }).click({ timeout: 1000 })
    await expect(items.first()).toBeVisible({ timeout: 1000 })
  }).toPass()
  await subject.getByRole('button', { expanded: true }).click()

  await expect(items).toHaveCount(0)
})

test('shows the drawing while a page loads', async ({ page }) => {
  await signIn(page)
  await page.route('**/api/exam-notices', async (route) => {
    await new Promise((resolve) => setTimeout(resolve, 2000))
    await route.continue()
  })
  await page.goto('/exam-notices')

  const loading = page.getByRole('status').filter({ hasText: 'Carregando…' })
  await expect(loading.locator('svg')).toBeVisible()
  await expect(page.getByRole('link', { name: /^Exemplo: Técnico/ })).toBeVisible()
  await expect(loading).toHaveCount(0)
})
