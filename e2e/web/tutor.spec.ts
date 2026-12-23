import { type Page, expect, test } from '@playwright/test'
import { signIn } from './support/auth'
import { chooseExamNotice } from './support/exam-notice'

const sampleReply = /ligue a sua assinatura do Claude ou do ChatGPT como o README mostra\./

async function missQuestionAndOpenTutor(page: Page) {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.goto('/practice/questions?topic=interpretacao-de-textos')
  await page.getByRole('button', { name: 'Certo' }).click()
  await expect(page.getByText('Não foi dessa vez.')).toBeVisible()
  await page.getByRole('button', { name: 'Tirar dúvida' }).click()
  await expect(page.getByRole('region', { name: 'Tirar dúvida' })).toBeFocused()
}

test('asks about a missed question and finds the conversation again', async ({ page }) => {
  await missQuestionAndOpenTutor(page)
  const conversation = page.getByRole('log', { name: 'Conversa' })
  await expect(page.getByText('sem fonte conferida. Pode errar.')).toBeVisible()

  await page.getByRole('button', { name: 'Por que errei?' }).click()
  await expect(conversation.getByText('Esta é uma resposta')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Parar' })).toBeVisible()
  await expect(conversation.getByText(sampleReply)).toBeVisible()

  await page.getByLabel('Sua dúvida').fill('E se fosse o contrário?')
  await page.getByRole('button', { name: 'Enviar' }).click()
  await expect(page.getByLabel('Sua dúvida')).toHaveValue('')
  await expect(conversation.getByText(sampleReply)).toHaveCount(2)

  await page.goto('/practice/questions?topic=interpretacao-de-textos&mode=Wrong')
  await expect(page.getByRole('button', { name: 'Tirar dúvida' })).toBeHidden()
  await page.getByRole('button', { name: 'Errado' }).click()
  await page.getByRole('button', { name: 'Tirar dúvida' }).click()
  await expect(conversation.getByText('Por que errei?')).toBeVisible()
  await expect(conversation.getByText('E se fosse o contrário?')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Por que está certo?' })).toBeVisible()
})

test('explains an empty message, and stopping gives the message back', async ({ page }) => {
  await missQuestionAndOpenTutor(page)
  const conversation = page.getByRole('log', { name: 'Conversa' })

  await page.getByRole('button', { name: 'Enviar' }).click()
  await expect(page.getByLabel('Sua dúvida')).toHaveAccessibleDescription('Escreva sua dúvida')

  await page.getByLabel('Sua dúvida').fill('Pode explicar melhor?')
  await page.keyboard.press('Enter')
  await expect(conversation.getByText('Esta é uma resposta')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Parar' })).toBeFocused()
  await page.keyboard.press('Enter')

  await expect(page.getByLabel('Sua dúvida')).toHaveValue('Pode explicar melhor?')
  await expect(page.getByLabel('Sua dúvida')).toBeFocused()
  await expect(conversation.getByText('Pode explicar melhor?')).toBeHidden()
  await expect(page.getByRole('alert')).toBeHidden()
})

test('a lost connection is explained and calls the tutor only once', async ({ page }) => {
  await missQuestionAndOpenTutor(page)
  let calls = 0
  await page.route('**/tutor-turns', (route) => {
    calls++
    return route.abort()
  })

  await page.getByRole('button', { name: 'Dê um exemplo' }).click()

  await expect(page.getByRole('alert')).toHaveText(
    'Não deu para responder agora. Tente de novo em instantes.',
  )
  await expect(page.getByLabel('Sua dúvida')).toHaveValue('Dê um exemplo')
  expect(calls).toBe(1)
})

test('leaving for the next question stops the reply', async ({ page }) => {
  await missQuestionAndOpenTutor(page)
  await page.getByRole('button', { name: 'Por que errei?' }).click()
  await expect(page.getByText('Esta é uma resposta')).toBeVisible()

  const stopped = page.waitForEvent('requestfailed', (request) =>
    request.url().includes('/tutor-turns'),
  )
  await page.getByRole('button', { name: 'Próxima' }).click()

  await stopped
  await expect(page.getByText('Esta é uma resposta')).toBeHidden()
})

test('fits on a phone', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 })
  await missQuestionAndOpenTutor(page)

  await page.getByLabel('Sua dúvida').fill('palavra'.repeat(60))
  await page.getByRole('button', { name: 'Enviar' }).click()
  await expect(page.getByText(sampleReply)).toBeVisible()

  const overflow = await page.evaluate(
    () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
  )
  expect(overflow).toBe(0)
})
