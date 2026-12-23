import { type Page, expect, test } from '@playwright/test'
import { signIn } from './support/auth'
import { chooseExamNotice } from './support/exam-notice'
import { returnToTab } from './support/tab'

const MINUTE = 60_000

async function openMockExams(page: Page) {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.goto('/dashboard')
  await page.getByRole('link', { name: 'Simulados' }).click()
  await expect(page.getByRole('heading', { name: 'Simulados', exact: true })).toBeVisible()
}

async function answer(page: Page, position: number, choice: 'Certo' | 'Errado') {
  await page.getByRole('button', { name: new RegExp(`^Questão ${position},`) }).click()
  const saved = page.waitForResponse((response) => response.url().endsWith('/choice'))
  await page
    .getByRole('article', { name: `Questão ${position} de` })
    .getByRole('button', { name: choice })
    .click()
  await saved
  await expect(page.getByRole('button', { name: `Questão ${position}, respondida` })).toBeVisible()
}

async function submit(page: Page) {
  await page.getByRole('button', { name: 'Entregar' }).click()
  await page.getByRole('button', { name: 'Entregar simulado' }).click()
  await expect(page.getByRole('heading', { name: 'Resultado' })).toBeVisible()
}

test('takes a short exam, reloads in the middle and sees the score', async ({ page }) => {
  await openMockExams(page)
  await page.getByRole('button', { name: 'Começar: 8 questões' }).click()
  await expect(page.getByRole('timer')).toHaveText('faltam 14 min')
  await expect(page.getByText('Questão 1 de 8')).toBeVisible()

  for (const position of [1, 2, 3, 4]) await answer(page, position, 'Certo')
  await page.reload()
  await expect(page.getByRole('button', { name: 'Questão 4, respondida' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Questão 5, em branco' })).toBeVisible()
  await expect(page.getByText('✓ gabarito')).toHaveCount(0)

  for (const position of [5, 6, 7, 8]) await answer(page, position, 'Certo')
  await page.getByRole('button', { name: 'Limpar resposta' }).click()
  await expect(page.getByRole('button', { name: 'Questão 8, em branco' })).toBeVisible()

  await page.getByRole('button', { name: 'Entregar' }).click()
  await expect(page.getByText('Você deixou 1 questão em branco.')).toBeVisible()
  await page.getByRole('button', { name: 'Entregar simulado' }).click()

  await expect(page.getByText('1 ponto de 8 (12%)')).toBeVisible()
  await expect(page.getByText('Certas 4 · Erradas 3 · Em branco 1')).toBeVisible()
  await expect(page.getByText('mínimo do edital')).toHaveCount(0)
  await expect(page.getByRole('article')).toHaveCount(3)
  await expect(page.getByRole('button', { name: 'Certo sua resposta' })).toHaveCount(3)
  await page.getByRole('button', { name: 'Em branco (1)' }).click()
  await expect(page.getByText('– Você deixou em branco')).toBeVisible()

  await page.goBack()
  await expect(page.getByRole('timer')).toHaveCount(0)
  await page.goto('/practice')
  await expect(page.getByText('No total: 4 de 7 certas')).toBeVisible()
  await page.goto('/mock-exams')
  await expect(page.getByText('Curto, 8 questões')).toBeVisible()
  await expect(page.getByText('1 ponto (12%)')).toBeVisible()
})

test('takes a short exam of the other exam notice', async ({ page }) => {
  await openMockExams(page)
  await expect(page.getByRole('combobox', { name: 'Edital' })).toHaveCount(0)
  await chooseExamNotice(page, /Exemplo: Analista Judiciário/)
  await page.goto('/mock-exams')

  await page.getByRole('combobox', { name: 'Edital' }).click()
  await page.getByRole('option', { name: 'Exemplo: Analista Judiciário' }).click()
  const started = page.waitForRequest((request) => request.method() === 'POST')
  await page
    .getByRole('button', { name: /^Começar: \d+ questões$/ })
    .last()
    .click()

  expect((await started).postDataJSON()).toMatchObject({ kind: 'ShortExam' })
  await expect(page.getByText(/^Questão 1 de /)).toBeVisible()
  await expect(page.getByText('Analista Judiciário', { exact: false }).first()).toBeVisible()
})

test('takes a whole exam and compares it with the minimum of the notice', async ({ page }) => {
  await openMockExams(page)
  await page.getByRole('button', { name: 'Começar: Exemplo: Técnico Administrativo' }).click()
  await expect(page.getByRole('timer')).toHaveText('faltam 2h20')
  await expect(page.getByText('Questão 1 de 9')).toBeVisible()
  await answer(page, 2, 'Certo')
  await answer(page, 3, 'Certo')
  await submit(page)

  await expect(page.getByText('3 pontos de 9 (33%)')).toBeVisible()
  await expect(page.getByText('Acima do mínimo do edital (3)')).toBeVisible()
  await expect(page.getByText('Em branco 6 · Anuladas 1')).toBeVisible()
  await expect(page.getByText('3 de 9 · mínimo 3 ✓ alcançado')).toBeVisible()
  await expect(page.getByText('Anulada: todos ganham o ponto')).toBeVisible()
  await expect(page.getByText(/aprovad/i)).toHaveCount(0)
})

test('keeps the question and the subject scores in view on a phone', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 400 })
  await openMockExams(page)
  await page.getByRole('button', { name: 'Começar: 8 questões' }).click()

  for (const [button, position] of [
    ['Próxima', 2],
    ['Questão 7, em branco', 7],
    ['Anterior', 6],
  ] as const) {
    await page.getByRole('button', { name: button }).click()
    const question = page.getByRole('article', { name: `Questão ${position} de 8` })
    await expect(question).toBeFocused()
    await expect(page.getByText(`Questão ${position} de 8`)).toBeInViewport()
    const timer = await page.getByRole('timer').boundingBox()
    const card = await question.boundingBox()
    expect(card?.y).toBeGreaterThan((timer?.y ?? 0) + (timer?.height ?? 0))
  }

  await submit(page)
  await page.getByRole('columnheader', { name: 'Matéria' }).scrollIntoViewIfNeeded()
  await expect(page.getByRole('columnheader', { name: 'Em branco' })).toBeInViewport({ ratio: 1 })
})

test('submits by itself when the time runs out', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 400 })
  await openMockExams(page)
  await page.clock.install()
  await page.reload()
  await page.getByRole('button', { name: 'Começar: 8 questões' }).click()
  await expect(page.getByRole('timer')).toHaveText('faltam 14 min')

  await page.clock.fastForward(5 * MINUTE)
  await expect(page.getByRole('timer')).toHaveText(/faltam (8:\d\d|9:00)/)
  await page.getByRole('button', { name: 'Entregar' }).scrollIntoViewIfNeeded()
  await expect(page.getByText('Reta final: menos de 10 minutos.')).toBeInViewport()
  await answer(page, 2, 'Certo')
  await expect(page.getByRole('timer')).toHaveText(/faltam 8:\d\d/)

  await page.clock.fastForward(9 * MINUTE)
  await expect(page.getByRole('heading', { name: 'Resultado' })).toBeVisible()
  await expect(page.getByText('1 ponto de 8 (12%)')).toBeVisible()
})

test('submits when the time runs out even after a submission failed', async ({ page }) => {
  await openMockExams(page)
  await page.clock.install()
  await page.reload()
  await page.getByRole('button', { name: 'Começar: 8 questões' }).click()
  await answer(page, 2, 'Certo')

  await page.route('**/submission', (route) => route.abort())
  await page.getByRole('button', { name: 'Entregar' }).click()
  await page.getByRole('button', { name: 'Entregar simulado' }).click()
  await expect(page.getByText('Não deu para entregar. Tente de novo em instantes.')).toBeVisible()
  await page.unroute('**/submission')

  await page.clock.fastForward(14 * MINUTE)
  await expect(page.getByRole('heading', { name: 'Resultado' })).toBeVisible()
  await expect(page.getByText('1 ponto de 8 (12%)')).toBeVisible()
})

test('shows an answer that was not saved and saves it again', async ({ page }) => {
  await openMockExams(page)
  await page.getByRole('button', { name: 'Começar: 8 questões' }).click()
  await page.route('**/choice', (route) => route.abort())
  await page.getByRole('button', { name: 'Certo' }).click()
  await expect(page.getByText('Esta resposta não foi salva.')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Questão 1, não foi salva' })).toBeVisible()
  await page.getByRole('button', { name: 'Entregar' }).click()
  await expect(page.getByText('1 questão sem salvar: volte e salve de novo.')).toBeVisible()
  await page.getByRole('button', { name: 'Voltar ao simulado' }).click()

  await page.unroute('**/choice')
  await page.getByRole('button', { name: 'Salvar de novo' }).click()
  await expect(page.getByRole('button', { name: 'Questão 1, respondida' })).toBeVisible()
  await page.reload()
  await expect(page.getByRole('button', { name: 'Questão 1, respondida' })).toBeVisible()
})

test('keeps the exam on screen when refreshing it fails', async ({ page }) => {
  await openMockExams(page)
  await page.getByRole('button', { name: 'Começar: 8 questões' }).click()
  await expect(page.getByText('Questão 1 de 8')).toBeVisible()

  const mockExamUrl = /\/api\/mock-exams\/[^/]+$/
  await page.route(mockExamUrl, (route) => route.fulfill({ status: 429 }))
  const refused = page.waitForResponse(mockExamUrl)
  await returnToTab(page)
  await refused

  await answer(page, 2, 'Certo')
  await expect(page.getByText('Questão 2 de 8')).toBeVisible()
})

test('waits for an answer on its way before submitting, and warns if it fails', async ({
  page,
}) => {
  await openMockExams(page)
  await page.getByRole('button', { name: 'Começar: 8 questões' }).click()
  const { promise: connectionLost, resolve: loseConnection } = Promise.withResolvers<void>()
  await page.route('**/choice', async (route) => {
    await connectionLost
    await route.abort()
  })
  await page.getByRole('button', { name: 'Certo' }).click()
  await page.getByRole('button', { name: 'Entregar' }).click()
  const confirm = page.getByRole('button', { name: 'Entregar simulado' })
  await expect(confirm).toBeDisabled()

  loseConnection()
  await expect(page.getByText('1 questão sem salvar: volte e salve de novo.')).toBeVisible()
  await expect(confirm).toBeEnabled()
})

test('explains that it cannot start offline and does not start later by itself', async ({
  page,
  context,
}) => {
  await openMockExams(page)
  const start = page.getByRole('button', { name: 'Começar: 8 questões' })
  await context.setOffline(true)
  await start.click()
  await expect(page.getByText('Não deu para começar. Tente de novo em instantes.')).toBeVisible()

  await context.setOffline(false)
  await expect(start).toBeEnabled()
  await page.reload()
  await expect(start).toBeEnabled()
})

test('leaves, comes back and discards the open exam', async ({ page }) => {
  await openMockExams(page)
  await page.getByRole('button', { name: 'Começar: 8 questões' }).click()
  await expect(page.getByRole('timer')).toBeVisible()
  await page.getByRole('link', { name: 'Passway' }).click()
  await expect(page.getByRole('link', { name: 'Continuar simulado' })).toBeVisible()
  await page.getByRole('link', { name: 'Simulados' }).click()
  await expect(page.getByRole('button', { name: 'Começar: 8 questões' })).toBeDisabled()
  await page.getByRole('link', { name: 'Continuar simulado' }).click()

  await page.getByRole('button', { name: 'Descartar' }).click()
  await page.getByRole('button', { name: 'Descartar simulado' }).click()
  await expect(page.getByRole('button', { name: 'Começar: 8 questões' })).toBeEnabled()
  await expect(page.getByRole('heading', { name: 'Anteriores' })).toHaveCount(0)
})
