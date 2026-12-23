import { type Page, expect, test } from '@playwright/test'
import { signIn } from './support/auth'
import { chooseExamNotice } from './support/exam-notice'
import { planWholeWeek } from './support/routine'

const sampleReply = /ligue a sua assinatura do Claude ou do ChatGPT como o README mostra\./

async function openAssistant(page: Page) {
  const assistant = page.getByRole('dialog', { name: 'Assistente' })
  await expect(async () => {
    if (!(await assistant.isVisible())) {
      await page.getByRole('button', { name: 'Assistente' }).click({ timeout: 1000 })
    }
    await expect(assistant).toBeFocused({ timeout: 1000 })
  }).toPass()
  return assistant
}

async function startWithExamNotice(page: Page) {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
}

test('answers on any page, shows what it read and keeps the conversation', async ({ page }) => {
  await startWithExamNotice(page)
  let assistant = await openAssistant(page)
  await expect(assistant.getByText('sem fonte conferida. Pode errar.')).toBeVisible()
  await expect(assistant.getByRole('button', { name: 'Nova conversa' })).toBeHidden()

  await assistant.getByRole('button', { name: 'Onde estou pior?' }).click()
  await expect(assistant.getByText('Esta é uma resposta')).toBeVisible()
  await expect(assistant.getByRole('link', { name: 'Seu progresso' })).toBeHidden()
  await expect(assistant.getByText(sampleReply)).toBeVisible()

  await assistant.getByRole('link', { name: 'Seu progresso' }).click()
  await expect(assistant).toBeHidden()
  await expect(page).toHaveURL('/practice')

  await page.reload()
  assistant = await openAssistant(page)
  const conversation = assistant.getByRole('log', { name: 'Conversa' })
  await expect(conversation.getByText('Onde estou pior?')).toBeVisible()
  await expect(assistant.getByRole('link', { name: 'Seu progresso' })).toBeVisible()
})

test('starts a new conversation', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await openAssistant(page)
  const conversation = assistant.getByRole('log', { name: 'Conversa' })
  await assistant.getByLabel('Sua dúvida').fill('Quantos dias faltam?')
  await page.keyboard.press('Enter')
  await expect(conversation.getByText(sampleReply)).toBeVisible()

  await assistant.getByRole('button', { name: 'Nova conversa' }).click()
  await expect(conversation.getByText('Quantos dias faltam?')).toBeHidden()
  await expect(assistant).toBeFocused()

  await page.reload()
  await openAssistant(page)
  await expect(assistant.getByLabel('Sua dúvida')).toBeVisible()
  await expect(assistant.getByText('Quantos dias faltam?')).toBeHidden()
})

test('keeps the conversation when a new one cannot start', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await openAssistant(page)
  await assistant.getByRole('button', { name: 'O que estudo hoje?' }).click()
  await expect(assistant.getByText(sampleReply)).toBeVisible()
  await page.route('**/assistant/turns', (route) => route.abort())

  await assistant.getByRole('button', { name: 'Nova conversa' }).click()

  await expect(assistant.getByRole('alert')).toHaveText(
    'Não deu para começar outra conversa. Tente de novo em instantes.',
  )
  await expect(assistant.getByText(sampleReply)).toBeVisible()
})

test('closing with the keyboard stops the reply', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await openAssistant(page)
  await assistant.getByRole('button', { name: 'Onde estou pior?' }).click()
  await expect(assistant.getByText('Esta é uma resposta')).toBeVisible()

  const stopped = page.waitForEvent('requestfailed', (request) =>
    request.url().includes('/assistant/turns'),
  )
  await page.keyboard.press('Escape')

  await stopped
  await expect(assistant).toBeHidden()
  await expect(page.getByRole('button', { name: 'Assistente' })).toBeFocused()
})

test('stopping gives the message and the focus back', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await openAssistant(page)
  await assistant.getByLabel('Sua dúvida').fill('Pode explicar melhor?')
  await page.keyboard.press('Enter')
  await expect(assistant.getByText('Esta é uma resposta')).toBeVisible()
  await expect(assistant.getByRole('button', { name: 'Parar' })).toBeFocused()

  await page.keyboard.press('Enter')

  await expect(assistant.getByLabel('Sua dúvida')).toHaveValue('Pode explicar melhor?')
  await expect(assistant.getByLabel('Sua dúvida')).toBeFocused()
})

test('explains why it does not answer without an exam notice', async ({ page }) => {
  await signIn(page)
  const assistant = await openAssistant(page)

  await assistant.getByRole('button', { name: 'O que estudo hoje?' }).click()

  await expect(assistant.getByRole('alert')).toHaveText('Escolha um edital antes de tirar dúvidas.')
  await expect(assistant.getByLabel('Sua dúvida')).toHaveValue('O que estudo hoje?')
})

test('does not answer during a mock exam', async ({ page }) => {
  await startWithExamNotice(page)
  await page.goto('/mock-exams')
  await page.getByRole('button', { name: 'Começar: 8 questões' }).click()
  await expect(page.getByText('Questão 1 de 8')).toBeVisible()
  const assistant = await openAssistant(page)

  await assistant.getByRole('button', { name: 'Explique um erro meu' }).click()

  await expect(assistant.getByRole('alert')).toHaveText(
    'Termine o simulado antes de falar com o assistente.',
  )
})

test('fits on a phone and does not pull back who is reading above', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 })
  await startWithExamNotice(page)
  const pageOverflow = () =>
    page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)
  expect(await pageOverflow()).toBe(0)
  const assistant = await openAssistant(page)
  const conversation = assistant.getByRole('log', { name: 'Conversa' })
  await assistant.getByLabel('Sua dúvida').fill('palavra'.repeat(60))
  await assistant.getByRole('button', { name: 'Enviar' }).click()
  await expect(conversation.getByText(sampleReply)).toBeInViewport()
  await expect(assistant.getByRole('button', { name: 'Enviar' })).toBeInViewport()
  expect(await pageOverflow()).toBe(0)

  await assistant.getByRole('button', { name: 'Onde estou pior?' }).click()
  await expect(conversation.getByText('Esta é uma resposta')).toHaveCount(2)
  await conversation.evaluate((log) => log.scrollTo({ top: 0 }))
  await expect(conversation.getByText(sampleReply)).toHaveCount(2)
  expect(await conversation.evaluate((log) => log.scrollTop)).toBe(0)
})

test('opens and closes with the keyboard shortcut', async ({ page }) => {
  await signIn(page)
  const assistant = await openAssistant(page)

  await page.keyboard.press('ControlOrMeta+k')
  await expect(assistant).toBeHidden()
  await page.keyboard.press('ControlOrMeta+k')
  await expect(assistant).toBeVisible()
})

test('prepares a day off that only happens after confirming', async ({ page }) => {
  await startWithExamNotice(page)
  await planWholeWeek(page)
  const assistant = await openAssistant(page)
  await assistant.getByLabel('Sua dúvida').fill('Quero folga hoje')
  await page.keyboard.press('Enter')

  const proposal = assistant.getByRole('region', { name: 'Sugestão do assistente' })
  await expect(proposal.getByText(/^Folga: Hoje, /)).toBeVisible()
  await proposal.getByRole('button', { name: 'Ver como fica' }).click()
  await page.getByRole('button', { name: 'Confirmar folga' }).click()

  await expect(assistant.getByText('Folga marcada.', { exact: false })).toBeVisible()
  await assistant.getByRole('link', { name: 'sua semana' }).click()
  await expect(assistant).toBeHidden()
  await expect(page.getByText('Folga. Descanse.')).toBeVisible()
})

test('leaves the proposals behind in a new conversation', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await openAssistant(page)
  await assistant.getByLabel('Sua dúvida').fill('Quero folga hoje')
  await page.keyboard.press('Enter')
  const proposal = assistant.getByRole('region', { name: 'Sugestão do assistente' })
  await expect(proposal).toBeVisible()

  await assistant.getByRole('button', { name: 'Nova conversa' }).click()

  await expect(proposal).toHaveCount(0)
})

test('drops a proposal the person does not want', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await openAssistant(page)
  await assistant.getByLabel('Sua dúvida').fill('Quero folga hoje')
  await page.keyboard.press('Enter')

  await assistant.getByRole('button', { name: 'Agora não' }).click()

  await expect(assistant.getByRole('region', { name: 'Sugestão do assistente' })).toHaveCount(0)
})

test('opens an earlier conversation and comes back', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await openAssistant(page)
  await assistant.getByRole('button', { name: 'Anteriores' }).click()
  await expect(assistant.getByText('Ainda não há nenhuma.', { exact: false })).toBeVisible()
  await assistant.getByRole('button', { name: 'Conversa atual' }).click()

  await assistant.getByLabel('Sua dúvida').fill('Quantos dias faltam?')
  await page.keyboard.press('Enter')
  await expect(assistant.getByText(sampleReply)).toBeVisible()
  await assistant.getByRole('button', { name: 'Nova conversa' }).click()
  await expect(assistant.getByText(sampleReply)).toBeHidden()

  await assistant.getByRole('button', { name: 'Anteriores' }).click()
  await assistant.getByRole('button', { name: /^Quantos dias faltam\?.* 1 mensagem$/ }).click()
  await expect(assistant.getByText(sampleReply)).toBeVisible()
  await assistant.getByRole('button', { name: 'Conversas anteriores' }).click()
  await assistant.getByRole('button', { name: 'Conversa atual' }).click()
  await expect(assistant.getByLabel('Sua dúvida')).toBeVisible()
})
