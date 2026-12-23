import { type Page, expect, test } from '@playwright/test'
import { signIn } from './support/auth'
import { chooseExamNotice } from './support/exam-notice'
import { planWholeWeek } from './support/routine'

const sampleReply = /ligue a sua assinatura do Claude ou do ChatGPT como o README mostra\./

async function openSearch(page: Page) {
  const search = page.getByRole('combobox', { name: 'Buscar ou perguntar' })
  await expect(async () => {
    if (!(await search.isVisible())) {
      await page.getByRole('button', { name: 'Assistente' }).click({ timeout: 1000 })
    }
    await expect(search).toBeFocused({ timeout: 1000 })
  }).toPass()
  return search
}

async function askFromSearch(page: Page, message: string) {
  const search = await openSearch(page)
  await search.fill(message)
  await page.getByRole('option', { name: `Perguntar: “${message}”` }).click()
  await expect(page).toHaveURL('/assistant')
  return page.getByRole('region', { name: 'Assistente' })
}

async function startWithExamNotice(page: Page) {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
}

test('answers on any page, shows what it read and keeps the conversation', async ({ page }) => {
  await startWithExamNotice(page)
  await openSearch(page)
  await page.getByRole('option', { name: 'Onde estou pior?' }).click()
  const assistant = page.getByRole('region', { name: 'Assistente' })
  await expect(assistant.getByText('sem fonte conferida. Pode errar.')).toBeVisible()
  await expect(assistant.getByText('Esta é uma resposta')).toBeVisible()
  await expect(assistant.getByRole('link', { name: 'Seu progresso' })).toBeHidden()
  await expect(assistant.getByText(sampleReply)).toBeVisible()

  await assistant.getByRole('link', { name: 'Seu progresso' }).click()
  await expect(page).toHaveURL('/practice')

  await page.reload()
  await openSearch(page)
  await page.keyboard.press('Enter')
  const conversation = assistant.getByRole('log', { name: 'Conversa' })
  await expect(conversation.getByText('Onde estou pior?')).toBeVisible()
  await expect(assistant.getByRole('link', { name: 'Seu progresso' })).toBeVisible()
})

test('starts a new conversation', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await askFromSearch(page, 'Quantos dias faltam?')
  const conversation = assistant.getByRole('log', { name: 'Conversa' })
  await expect(conversation.getByText(sampleReply)).toBeVisible()

  await assistant.getByRole('button', { name: 'Nova conversa' }).click()
  await expect(conversation.getByText('Quantos dias faltam?')).toBeHidden()
  await expect(assistant.getByLabel('Sua dúvida')).toBeFocused()

  await page.reload()
  await openSearch(page)
  await expect(page.getByRole('option', { name: 'Onde estou pior?' })).toBeVisible()
  await expect(page.getByRole('option', { name: /^Continuar a conversa/ })).toHaveCount(0)
})

test('keeps the conversation when a new one cannot start', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await askFromSearch(page, 'O que estudo hoje?')
  await expect(assistant.getByText(sampleReply)).toBeVisible()
  await page.route('**/assistant/turns', (route) => route.abort())

  await assistant.getByRole('button', { name: 'Nova conversa' }).click()

  await expect(assistant.getByRole('alert')).toHaveText(
    'Não deu para começar outra conversa. Tente de novo em instantes.',
  )
  await expect(assistant.getByText(sampleReply)).toBeVisible()
})

test('keeps answering while the person looks at another page', async ({ page }) => {
  await startWithExamNotice(page)
  const launcher = page.getByRole('button', { name: 'Assistente' })
  await expect(launcher).not.toHaveAttribute('aria-current')
  const assistant = await askFromSearch(page, 'Onde estou pior?')
  await expect(launcher).toHaveAttribute('aria-current', 'page')
  await expect(assistant.getByRole('button', { name: 'Parar' })).toBeFocused()

  await page.getByRole('link', { name: 'Editais' }).click()
  await expect(page).toHaveURL('/exam-notices')
  await expect(launcher).not.toHaveAttribute('aria-current')
  await page.goBack()

  await expect(assistant.getByText(sampleReply)).toBeVisible()
})

test('stopping gives the message and the focus back', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await askFromSearch(page, 'Onde estou pior?')
  await expect(assistant.getByText(sampleReply)).toBeVisible()
  await assistant.getByLabel('Sua dúvida').fill('Pode explicar melhor?')
  await page.keyboard.press('Enter')
  await expect(assistant.getByText('Esta é uma resposta')).toHaveCount(2)
  await expect(assistant.getByRole('button', { name: 'Parar' })).toBeFocused()

  await page.keyboard.press('Enter')

  await expect(assistant.getByLabel('Sua dúvida')).toHaveValue('Pode explicar melhor?')
  await expect(assistant.getByLabel('Sua dúvida')).toBeFocused()
})

test('explains why it does not answer without an exam notice', async ({ page }) => {
  await signIn(page)

  const assistant = await askFromSearch(page, 'O que estudo hoje?')

  await expect(assistant.getByRole('alert')).toHaveText('Escolha um edital antes de tirar dúvidas.')
  await expect(assistant.getByLabel('Sua dúvida')).toHaveValue('O que estudo hoje?')
})

test('does not answer during a mock exam', async ({ page }) => {
  await startWithExamNotice(page)
  await page.goto('/mock-exams')
  await page.getByRole('button', { name: 'Começar: 8 questões' }).click()
  await expect(page.getByText('Questão 1 de 8')).toBeVisible()

  const assistant = await askFromSearch(page, 'Explique um erro meu')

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
  const assistant = await askFromSearch(page, 'palavra'.repeat(60))
  const conversation = assistant.getByRole('log', { name: 'Conversa' })
  await expect(conversation.getByText(sampleReply)).toBeInViewport()
  await expect(assistant.getByRole('button', { name: 'Enviar' })).toBeInViewport()
  expect(await pageOverflow()).toBe(0)

  await assistant.getByLabel('Sua dúvida').fill('Onde estou pior?')
  await page.keyboard.press('Enter')
  await expect(conversation.getByText('Esta é uma resposta')).toHaveCount(2)
  await conversation.evaluate((log) => log.scrollTo({ top: 0 }))
  await expect(conversation.getByText(sampleReply)).toHaveCount(2)
  expect(await conversation.evaluate((log) => log.scrollTop)).toBe(0)
})

test('opens and closes with the keyboard shortcut', async ({ page }) => {
  await signIn(page)
  const search = await openSearch(page)

  await page.keyboard.press('ControlOrMeta+k')
  await expect(search).toBeHidden()
  await expect(page.getByRole('button', { name: 'Assistente' })).toBeFocused()
  await page.keyboard.press('ControlOrMeta+k')
  await expect(search).toBeFocused()
})

test('finds pages, topics, sessions and exam notices with the keyboard alone', async ({ page }) => {
  await startWithExamNotice(page)
  await planWholeWeek(page)
  const search = await openSearch(page)
  const option = (name: RegExp) => page.getByRole('option', { name })

  await search.fill('seguranca informacao')
  await expect(option(/^Segurança da informação/).first()).toHaveAttribute('aria-selected', 'true')
  await search.fill('tecnico exemplo')
  await expect(option(/^Exemplo: Técnico Administrativo/)).toBeVisible()
  await search.fill('hoje')
  await expect(page.getByRole('group', { name: 'Sessões da semana' })).toBeVisible()

  await search.fill('simul')
  await expect(option(/^Simulados/)).toHaveAttribute('aria-selected', 'true')
  await page.keyboard.press('ArrowUp')
  await expect(option(/^Perguntar: “simul”/)).toHaveAttribute('aria-selected', 'true')
  await page.keyboard.press('ArrowDown')
  await page.keyboard.press('Enter')

  await expect(page).toHaveURL('/mock-exams')
  await expect(search).toBeHidden()
})

test('starts a conversation with what the search does not find', async ({ page }) => {
  await startWithExamNotice(page)
  const search = await openSearch(page)

  await search.fill('Como decoro prazos?')
  await expect(page.getByRole('option')).toHaveCount(1)
  await page.keyboard.press('Enter')

  const conversation = page.getByRole('log', { name: 'Conversa' })
  await expect(conversation.getByText('Como decoro prazos?')).toBeVisible()
  await expect(conversation.getByText(sampleReply)).toBeVisible()
})

test('keeps what was typed when the conversation cannot start', async ({ page }) => {
  await startWithExamNotice(page)
  await page.route('**/assistant/turns', (route) =>
    route.request().method() === 'DELETE' ? route.abort() : route.continue(),
  )

  const search = await openSearch(page)
  await search.fill('Como decoro prazos?')
  await page.keyboard.press('Enter')

  await expect(page.getByRole('alert')).toHaveText(
    'Não deu para começar outra conversa. Tente de novo em instantes.',
  )
  await expect(search).toHaveValue('Como decoro prazos?')
})

test('prepares a day off that only happens after confirming', async ({ page }) => {
  await startWithExamNotice(page)
  await planWholeWeek(page)
  const assistant = await askFromSearch(page, 'Quero folga hoje')

  const proposal = assistant.getByRole('region', { name: 'Sugestão do assistente' })
  await expect(proposal.getByText(/^Folga: Hoje, /)).toBeVisible()
  await proposal.getByRole('button', { name: 'Ver como fica' }).click()
  await page.getByRole('button', { name: 'Confirmar folga' }).click()

  await expect(assistant.getByText('Folga marcada.', { exact: false })).toBeVisible()
  await assistant.getByRole('link', { name: 'sua semana' }).click()
  await expect(page.getByText('Folga. Descanse.')).toBeVisible()
})

test('leaves the proposals behind in a new conversation', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await askFromSearch(page, 'Quero folga hoje')
  const proposal = assistant.getByRole('region', { name: 'Sugestão do assistente' })
  await expect(proposal).toBeVisible()

  await assistant.getByRole('button', { name: 'Nova conversa' }).click()

  await expect(proposal).toHaveCount(0)
})

test('drops a proposal the person does not want', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await askFromSearch(page, 'Quero folga hoje')

  await assistant.getByRole('button', { name: 'Agora não' }).click()

  await expect(assistant.getByRole('region', { name: 'Sugestão do assistente' })).toHaveCount(0)
})

test('finds an earlier conversation, with its time, and comes back', async ({ page }) => {
  await startWithExamNotice(page)
  const assistant = await askFromSearch(page, 'Quantos dias faltam?')
  await expect(assistant.getByText(sampleReply)).toBeVisible()
  await assistant.getByRole('button', { name: 'Nova conversa' }).click()
  await expect(assistant.getByRole('heading', { name: /O que vamos ver\?$/ })).toBeVisible()

  await openSearch(page)
  await page
    .getByRole('option', { name: /^Quantos dias faltam\?.*Hoje às \d\d:\d\d · 1 mensagem$/ })
    .click()
  await expect(page.getByRole('heading', { name: 'Quantos dias faltam?' })).toBeVisible()
  await expect(page.getByRole('log', { name: 'Conversa' }).getByText(sampleReply)).toBeVisible()

  await page.getByRole('link', { name: 'Conversa atual' }).click()
  await expect(assistant.getByLabel('Sua dúvida')).toBeFocused()
  await page
    .getByRole('navigation', { name: 'Conversas' })
    .getByRole('link', { name: /^Quantos dias faltam\?.*Hoje às \d\d:\d\d$/ })
    .click()
  await expect(page.getByRole('heading', { name: 'Quantos dias faltam?' })).toBeVisible()
})

test('writes more than one line before sending', async ({ page }) => {
  await startWithExamNotice(page)
  await page.goto('/assistant')
  const message = page.getByLabel('Sua dúvida')
  await expect(message).toBeFocused()

  await page.keyboard.type('Primeira linha')
  await page.keyboard.press('Shift+Enter')
  await page.keyboard.type('Segunda linha')
  await expect(message).toHaveValue('Primeira linha\nSegunda linha')
  await page.keyboard.press('Enter')

  const log = page.getByRole('log', { name: 'Conversa' })
  await expect(log.getByText('Segunda linha')).toBeVisible()
  await expect(log.getByText('Esta é uma resposta de exemplo')).toBeVisible()
  await expect(message).toBeEnabled()
  await expect(message).toHaveValue('')
})
