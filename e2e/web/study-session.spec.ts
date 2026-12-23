import { type Page, expect, test } from '@playwright/test'
import { signIn } from './support/auth'
import { chooseExamNotice } from './support/exam-notice'
import { planWholeWeek } from './support/routine'

async function startWithWeek(page: Page) {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await planWholeWeek(page)
}

async function answerAll(page: Page) {
  const summary = page.getByRole('heading', { name: 'Sessão concluída' })
  const question = page.getByRole('article', { name: /^Questão / })
  await expect(question).toBeVisible()
  while (!(await summary.isVisible())) {
    await question.getByRole('button').first().click()
    await question.getByRole('button', { name: /^(Próxima|Terminar)$/ }).click()
  }
}

test('reads, answers the questions and finishes the session by itself', async ({ page }) => {
  await startWithWeek(page)
  await page.goto('/dashboard')
  const today = page.getByRole('region', { name: 'Sessões de hoje' })

  await today
    .getByRole('button', { name: /^Estudar: / })
    .first()
    .click()
  await expect(page).toHaveURL(/\/study-plan\/sessions\//)
  await page.getByRole('button', { name: 'Ir para as questões' }).click()
  await answerAll(page)

  await expect(page.getByText(/^Você acertou \d+ de \d+\.$/)).toBeVisible()
  await page.getByRole('link', { name: 'Voltar para hoje' }).last().click()
  await expect(today.getByRole('button', { name: /^Desfazer: / })).toHaveCount(1)
})

test('continues a started session where it stopped', async ({ page }) => {
  await startWithWeek(page)
  await page.goto('/dashboard')
  await page
    .getByRole('listitem')
    .filter({ hasText: /depois \d+ questões/ })
    .getByRole('button', { name: /^Estudar: / })
    .first()
    .click()
  await page.getByRole('button', { name: 'Ir para as questões' }).click()
  await page.getByRole('group', { name: 'Alternativas' }).getByRole('button').first().click()
  await expect(page.getByText(/^1 de \d+ respondidas$/)).toBeVisible()

  await page.goto('/dashboard')
  await page.getByRole('link', { name: /^Continuar: / }).click()

  await expect(page.getByText(/^1 de \d+ respondidas$/)).toBeVisible()
  await expect(page.getByText(/O gabarito é/)).toBeHidden()
})

test('explains when a session does not exist anymore', async ({ page }) => {
  await signIn(page)
  await page.goto('/study-plan/sessions/01900000-0000-7000-8000-000000000000')

  await expect(page.getByRole('heading', { name: 'Não achamos esta sessão' })).toBeVisible()
})

test('takes today off after seeing what changes and undoes it', async ({ page }) => {
  await startWithWeek(page)
  await page.goto('/dashboard')
  const today = page.getByRole('region', { name: 'Sessões de hoje' })

  await today.getByRole('button', { name: 'Hoje não dá' }).click()
  const dialog = page.getByRole('dialog', { name: 'Tirar folga' })
  await expect(
    dialog.getByText(
      /^(Vai para outro dia|Não cabe mais nesta semana|O resto da semana continua igual\.)$/,
    ),
  ).not.toHaveCount(0)
  await dialog.getByRole('button', { name: 'Confirmar folga' }).click()

  await expect(dialog).toBeHidden()
  const dayOff = page.getByRole('region', { name: 'Hoje é folga' })
  await expect(dayOff).toBeVisible()
  await expect(dayOff.getByRole('heading')).toBeFocused()
  await expect(page.getByRole('button', { name: /^Estudar: / })).toHaveCount(0)

  await dayOff.getByRole('button', { name: /^Desfazer folga: / }).click()
  await expect(today.getByRole('button', { name: /^Estudar: / }).first()).toBeVisible()
})

test('takes a day off from the week', async ({ page }) => {
  await startWithWeek(page)
  const today = page.getByRole('region', { name: /^Hoje, / })

  await today.getByRole('button', { name: /^Tirar folga: Hoje, / }).click()
  await page.getByRole('button', { name: 'Confirmar folga' }).click()

  await expect(today.getByText('Folga. Descanse.')).toBeVisible()
  await expect(today.getByRole('heading')).toBeFocused()
  await today.getByRole('button', { name: /^Desfazer folga: / }).click()
  await expect(today.getByRole('button', { name: /^Estudar: / }).first()).toBeVisible()
})

test('offers a short session when nothing is planned', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.goto('/dashboard')

  const extra = page.getByRole('region', { name: 'Quer estudar um pouco hoje?' })
  await extra.getByRole('button', { name: /por 15 min$/ }).click()

  await expect(page).toHaveURL(/\/study-plan\/sessions\//)
  await expect(page.getByText(/ · 15 min$/)).toBeVisible()
})
