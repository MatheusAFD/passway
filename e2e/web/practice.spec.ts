import { expect, test } from '@playwright/test'
import { signIn } from './support/auth'
import { chooseExamNotice } from './support/exam-notice'
import { returnToTab } from './support/tab'

test('misses a question, sees the accuracy and gets it right later', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.getByRole('link', { name: 'Passway' }).click()
  await page.getByRole('link', { name: 'Praticar', exact: true }).click()

  const portuguese = page.getByRole('region', { name: 'Língua Portuguesa' })
  await expect(portuguese.getByText('ainda sem respostas').first()).toBeVisible()
  await expect(portuguese.getByRole('link', { name: 'Praticar Língua Portuguesa' })).toBeVisible()
  await portuguese.getByRole('button', { name: 'Língua Portuguesa' }).click()
  await portuguese.getByRole('link', { name: 'Compreensão e interpretação de textos' }).click()

  await expect(page.getByText('Língua Portuguesa › Compreensão')).toBeVisible()
  await expect(page.getByText('Cebraspe · Órgão de exemplo')).toBeVisible()
  await expect(page.getByText('A biblioteca do bairro reabriu em março.')).toBeVisible()
  await page.getByRole('button', { name: 'Certo' }).click()
  await expect(page.getByText('Não foi dessa vez. O gabarito é Errado.')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Errado ✓ gabarito' })).toHaveCSS('opacity', '1')
  await expect(page.getByRole('button', { name: 'Certo sua resposta' })).toHaveCSS('opacity', '1')

  await page.getByRole('button', { name: 'Próxima' }).click()
  await expect(page.getByText('a estante coletiva deixou de ser usada')).toBeHidden()
  await page.getByRole('link', { name: 'Ver meu progresso' }).click()

  await expect(portuguese.getByText('0 de 1 certa · 0%').first()).toBeVisible()
  await page.getByRole('link', { name: 'Refazer o que errei (1)' }).click()
  await expect(page.getByText('a estante coletiva deixou de ser usada')).toBeVisible()
  await page.getByRole('button', { name: 'Errado' }).click()
  await expect(page.getByText('Isso! O gabarito é Errado.')).toBeVisible()
  await page.getByRole('button', { name: 'Próxima' }).click()
  await expect(
    page.getByRole('heading', { name: 'Você passou por todas as questões daqui.' }),
  ).toBeVisible()

  await page.getByRole('link', { name: 'Ver meu progresso' }).click()
  await expect(portuguese.getByText('1 de 1 certa · 100%').first()).toBeVisible()
  await expect(page.getByRole('link', { name: /Refazer/ })).toBeHidden()

  await page.getByRole('link', { name: 'Passway' }).click()
  await expect(
    page.getByRole('region', { name: 'Seus acertos' }).getByText('1 de 1 certa'),
  ).toBeVisible()
})

test('answers multiple choice using only the keyboard', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Analista Judiciário/)
  await page.goto('/practice/questions?topic=probabilidade')

  await expect(page.getByText('Um dado comum é lançado uma vez.')).toBeVisible()
  const option = page.getByRole('button', { name: 'B 1/3.' })
  await expect(async () => {
    await page.keyboard.press('Tab')
    await expect(option).toBeFocused({ timeout: 100 })
  }).toPass()
  await page.keyboard.press('Enter')
  await expect(page.getByText('Isso! O gabarito é letra B.')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Próxima' })).toBeFocused()
})

test('counts an answer once when the reply gets lost and the person tries again', async ({
  page,
}) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.goto('/practice/questions?topic=pontuacao')
  await page.route(
    '**/api/practice/answers',
    async (route) => {
      await route.fetch()
      await route.abort()
    },
    { times: 1 },
  )

  await page.getByRole('button', { name: 'Certo' }).click()
  await expect(page.getByText('Não deu para salvar sua resposta.')).toBeVisible()
  await page.getByRole('button', { name: 'Certo' }).click()
  await expect(page.getByText(/O gabarito é/)).toBeVisible()
  await page.goto('/practice')

  await expect(
    page
      .getByRole('region', { name: 'Língua Portuguesa' })
      .getByText(/ de 1 certa/)
      .first(),
  ).toBeVisible()
})

test('skipping does not count as a mistake', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.goto('/practice/questions?topic=pontuacao')

  await expect(page.getByText('A vírgula empregada após “reforma”')).toBeVisible()
  await page.getByRole('button', { name: 'Pular' }).click()
  await expect(page.getByText('A vírgula empregada após “reforma”')).toBeHidden()
  await page.goto('/practice')

  await expect(page.getByRole('heading', { name: 'Praticar' })).toBeVisible()
  await expect(page.getByRole('link', { name: /Refazer/ })).toBeHidden()
})

test('keeps the answered question on screen when returning to the tab', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.goto('/practice/questions?topic=pontuacao')
  await page.getByRole('button', { name: 'Certo' }).click()
  const feedback = page.getByText(/O gabarito é/)
  await expect(feedback).toBeVisible()

  let questionsAsked = 0
  page.on('request', (request) => {
    if (request.url().includes('/questions/next')) questionsAsked++
  })
  await returnToTab(page)
  await expect(feedback).toBeVisible()
  await page.getByRole('button', { name: 'Próxima' }).click()
  await expect(feedback).toBeHidden()
  expect(questionsAsked).toBe(1)
})

test('asks for an exam notice before practising', async ({ page }) => {
  await signIn(page)

  await page.goto('/practice')
  await expect(page.getByRole('heading', { name: 'Qual prova você quer fazer?' })).toBeVisible()

  await page.goto('/practice/questions')
  await expect(page.getByRole('heading', { name: 'Qual prova você quer fazer?' })).toBeVisible()
})
