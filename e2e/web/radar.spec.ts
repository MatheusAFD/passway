import { type Page, expect, test } from '@playwright/test'
import type { TutorEvent, TutorTurnResponse } from '../../packages/api-types/src'
import { signIn } from './support/auth'

const searchesUrl = '**/api/radar/searches'
const decisionUrl = '**/api/radar/contests/*/decision'
const court = 'Exemplo: Técnico Judiciário'
const city = 'Exemplo: Assistente Administrativo'
const university = 'Exemplo: Analista'

const getInterests = (page: Page) => page.getByRole('region', { name: 'Seus interesses' })
const getResults = (page: Page) => page.getByRole('region', { name: 'Resultados' })
const getDismissed = (page: Page) => page.getByRole('region', { name: /^Dispensados/ })
const getContest = (page: Page, name: string) => page.getByRole('heading', { name, exact: true })

async function openRadar(page: Page) {
  await signIn(page)
  await page.goto('/radar')
  await expect(page.getByRole('heading', { name: 'Radar', exact: true })).toBeVisible()
}

async function searchContests(page: Page) {
  await openRadar(page)
  await page.getByRole('button', { name: 'Buscar agora' }).click()
  await expect(getResults(page).getByRole('listitem')).toHaveCount(3)
}

test('explains the first visit and finds contests', async ({ page }) => {
  const { promise: found, resolve: finishSearch } = Promise.withResolvers<void>()
  await page.route(searchesUrl, async (route) => {
    await found
    await route.continue()
  })
  await openRadar(page)
  await expect(page.getByRole('combobox', { name: 'Estado' })).toHaveText('Brasil inteiro')
  await expect(page.getByRole('combobox', { name: 'Área' })).toHaveText('Todas as áreas')
  await expect(
    page.getByRole('heading', { name: 'Vamos procurar concursos para você' }),
  ).toBeVisible()

  await page.getByRole('button', { name: 'Buscar agora' }).click()

  const progress = page
    .getByRole('status')
    .filter({ hasText: 'Procurando concursos na internet. Leva até um minuto.' })
  await expect(progress).toBeVisible()
  await expect(async () => {
    const area = await progress.boundingBox()
    const text = await progress.getByText('Procurando concursos').boundingBox()
    const animation = await progress.locator('svg').boundingBox()
    if (!area || !text || !animation) throw new Error('The progress is not on the screen')
    const center = area.x + area.width / 2
    expect(Math.abs(text.x + text.width / 2 - center)).toBeLessThan(2)
    expect(Math.abs(animation.x + animation.width / 2 - center)).toBeLessThan(2)
    expect(animation.y).toBeGreaterThanOrEqual(text.y + text.height)
  }).toPass({ timeout: 5000 })
  await expect(page.getByRole('button', { name: 'Buscar agora' })).toBeDisabled()
  finishSearch()

  const contests = getResults(page).getByRole('listitem')
  await expect(contests).toHaveCount(3)
  await expect(progress).toHaveCount(0)
  await expect(contests.nth(0).getByRole('heading', { name: city })).toBeVisible()
  await expect(contests.nth(0).getByText('Faltam 5 dias')).toBeVisible()
  await expect(contests.nth(0).getByText('12 vagas', { exact: true })).toBeVisible()
  await expect(contests.nth(0).getByText('Confira no edital')).toBeVisible()
  await expect(contests.nth(1).getByText('40 vagas · R$ 5.200 · Banca de exemplo')).toBeVisible()
  await expect(contests.nth(1).getByText('Inscrições abertas')).toBeVisible()
  await expect(contests.nth(1).getByText('Fonte oficial')).toBeVisible()
  await expect(contests.nth(2).getByText('Previsto')).toBeVisible()
  await expect(contests.nth(2).getByText('Prazo não informado')).toBeVisible()
  await expect(page.getByText(/^Atualizado hoje às \d{2}:\d{2}$/)).toBeVisible()
  await expect(page.getByRole('button', { name: 'Buscar de novo' })).toBeEnabled()

  const link = contests.nth(1).getByRole('link', { name: court })
  await expect(link).toHaveText('concurso.exemplo.jus.br')
  await expect(link).toHaveAttribute('target', '_blank')
  await expect(link).toHaveAttribute('rel', 'noopener noreferrer')
})

test('keeps what was chosen and brings a dismissed contest back', async ({ page }) => {
  await searchContests(page)
  await expect(getInterests(page)).toHaveCount(0)
  await expect(getDismissed(page)).toHaveCount(0)

  await page.getByRole('button', { name: `Tenho interesse: ${court}` }).click()
  await expect(getInterests(page).getByRole('heading', { name: court })).toBeVisible()
  await expect(getContest(page, university)).toBeFocused()
  const dismissal = page.waitForResponse(decisionUrl)
  await page.getByRole('button', { name: `Dispensar: ${city}` }).click()
  await dismissal
  await expect(page.getByRole('button', { name: 'Dispensados (1)' })).toBeVisible()
  await expect(getResults(page).getByRole('listitem')).toHaveCount(1)

  await page.reload()
  await expect(getInterests(page).getByRole('listitem')).toHaveCount(1)
  await expect(getInterests(page).getByRole('heading', { name: court })).toBeVisible()
  await expect(getResults(page).getByRole('listitem')).toHaveCount(1)
  await expect(getContest(page, university)).toBeVisible()
  await expect(getContest(page, city)).toBeHidden()

  await page.getByRole('button', { name: 'Dispensados (1)' }).click()
  await page.getByRole('button', { name: `Trazer de volta: ${city}` }).click()
  await expect(getResults(page).getByRole('heading', { name: city })).toBeVisible()
  await expect(getDismissed(page)).toHaveCount(0)
  await expect(page.getByRole('heading', { name: 'Resultados' })).toBeFocused()

  await page.getByRole('button', { name: `Remover interesse: ${court}` }).click()
  await expect(getResults(page).getByRole('listitem')).toHaveCount(3)
  await expect(getInterests(page)).toHaveCount(0)
})

test('shows what was saved for each filter', async ({ page }) => {
  await searchContests(page)
  await page.getByRole('button', { name: `Tenho interesse: ${court}` }).click()
  await expect(getInterests(page).getByRole('listitem')).toHaveCount(1)

  await page.getByRole('combobox', { name: 'Estado' }).click()
  await page.getByRole('option', { name: 'São Paulo' }).click()
  await expect(page).toHaveURL('/radar?region=SP&area=Any')
  await expect(page.getByRole('button', { name: 'Buscar agora' })).toBeEnabled()
  await expect(
    page.getByRole('heading', { name: 'Vamos procurar concursos para você' }),
  ).toBeVisible()
  await expect(getInterests(page).getByRole('heading', { name: court })).toBeVisible()

  await page.getByRole('combobox', { name: 'Estado' }).click()
  await page.getByRole('option', { name: 'Brasil inteiro' }).click()
  await expect(getResults(page).getByRole('listitem')).toHaveCount(2)
  await expect(page.getByRole('button', { name: 'Buscar de novo' })).toBeEnabled()
})

test('explains a search with nothing found', async ({ page }) => {
  await page.route(searchesUrl, (route) =>
    route.fulfill({
      json: { region: 'BR', area: 'Any', searchedAt: new Date().toISOString(), contests: [] },
    }),
  )
  await openRadar(page)

  await page.getByRole('button', { name: 'Buscar agora' }).click()

  await expect(page.getByRole('heading', { name: 'Nenhum concurso encontrado' })).toBeVisible()
})

test('explains a refused search and does not repeat it', async ({ page }) => {
  const detail = 'Escolha qual IA vai buscar em "Conectar IA" e tente de novo.'
  let searchCount = 0
  await page.route(searchesUrl, (route) => {
    searchCount++
    return route.fulfill({
      status: 409,
      contentType: 'application/problem+json',
      json: { status: 409, detail },
    })
  })
  await openRadar(page)

  await page.getByRole('button', { name: 'Buscar agora' }).click()

  const alert = page.getByRole('alert')
  await expect(alert.getByText(detail)).toBeVisible()
  await expect(page.getByRole('button', { name: 'Buscar agora' })).toBeEnabled()
  await alert.getByRole('link', { name: 'Conectar IA' }).click()
  await expect(page).toHaveURL('/ai-accounts')
  expect(searchCount).toBe(1)
})

test('stops the search when the person leaves', async ({ page }) => {
  await page.route(searchesUrl, () => {})
  await openRadar(page)
  await page.getByRole('button', { name: 'Buscar agora' }).click()
  await expect(page.getByRole('button', { name: 'Buscar agora' })).toBeDisabled()
  const stopped = page.waitForEvent('requestfailed', (request) =>
    request.url().endsWith('/api/radar/searches'),
  )

  await page.getByRole('link', { name: 'Editais' }).click()

  await stopped
})

test('puts a contest back when the choice cannot be saved', async ({ page }) => {
  await searchContests(page)
  await page.route(decisionUrl, (route) => route.abort())

  await page.getByRole('button', { name: `Dispensar: ${court}` }).click()

  await expect(
    getResults(page)
      .getByRole('listitem')
      .filter({ has: getContest(page, court) })
      .getByRole('alert'),
  ).toHaveText('Não deu para salvar sua escolha. Tente de novo em instantes.')
  await expect(getResults(page).getByRole('listitem')).toHaveCount(3)
  await expect(getDismissed(page)).toHaveCount(0)
})

test('refreshes after a reply of the assistant that used the radar', async ({ page }) => {
  const { promise: asked, resolve: finishReply } = Promise.withResolvers<void>()
  const turn: TutorTurnResponse = {
    id: '01a2a4e9-42f0-7b47-a767-c78b30331469',
    message: 'Que concursos há?',
    reply: 'Há concursos abertos.',
    sources: ['Radar'],
  }
  const events: TutorEvent[] = [
    { type: 'source', source: 'Radar' },
    { type: 'delta', text: turn.reply },
    { type: 'done', turnId: turn.id },
  ]
  const savedTurns: TutorTurnResponse[] = []
  await page.route('**/api/assistant/turns', async (route) => {
    const method = route.request().method()
    if (method === 'GET') return route.fulfill({ json: savedTurns })
    if (method !== 'POST') return route.fallback()
    await asked
    savedTurns.push(turn)
    await route.fulfill({
      contentType: 'text/event-stream',
      body: events.map((event) => `data: ${JSON.stringify(event)}\n\n`).join(''),
    })
  })
  await openRadar(page)
  await page.getByRole('button', { name: 'Assistente' }).click()
  await page.getByRole('combobox', { name: 'Buscar ou perguntar' }).fill(turn.message)
  await page.getByRole('option', { name: `Perguntar: “${turn.message}”` }).click()
  await expect(page).toHaveURL('/assistant')
  await page.getByRole('link', { name: 'Radar' }).click()
  await expect(page.getByRole('button', { name: 'Buscar agora' })).toBeEnabled()
  const refreshed = page.waitForRequest('**/api/radar')

  finishReply()

  await refreshed
  await page.getByRole('button', { name: 'Assistente' }).click()
  await page.keyboard.press('Enter')
  await page
    .getByRole('region', { name: 'Assistente' })
    .getByRole('link', { name: 'Radar' })
    .click()
  await expect(page).toHaveURL('/radar')
})

test('explains a failure to open the page', async ({ page }) => {
  await signIn(page)
  await page.route('**/api/radar', (route) => route.abort())
  await page.goto('/radar')

  await expect(page.getByRole('heading', { name: 'Algo não funcionou por aqui' })).toBeVisible({
    timeout: 15_000,
  })
  await page.unroute('**/api/radar')
  await page.getByRole('button', { name: 'Tentar de novo' }).click()
  await expect(page.getByRole('heading', { name: 'Radar', exact: true })).toBeVisible()
})

test('is the second place in the sidebar', async ({ page }) => {
  await signIn(page)

  await page.getByRole('navigation', { name: 'Principal' }).getByRole('link').nth(1).click()

  await expect(page).toHaveURL('/radar')
  await expect(page.getByRole('link', { name: 'Radar' })).toHaveAttribute('aria-current', 'page')
})

test('opens from the exam notices on a phone and fits', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 })
  await signIn(page)
  const places = page.getByRole('navigation', { name: 'Principal' }).getByRole('link')
  await expect(places).toHaveCount(5)

  await places.filter({ hasText: 'Editais' }).click()
  await page.getByRole('link', { name: 'Ver o Radar' }).click()
  await expect(page).toHaveURL('/radar')
  await page.getByRole('button', { name: 'Buscar agora' }).click()
  await expect(getResults(page).getByRole('listitem')).toHaveCount(3)
  await page.getByRole('button', { name: `Tenho interesse: ${court}` }).click()
  await page.getByRole('button', { name: `Dispensar: ${city}` }).click()
  await page.getByRole('button', { name: 'Dispensados (1)' }).click()
  await expect(getContest(page, city)).toBeVisible()

  await expect(places).toHaveCount(5)
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    ),
  ).toBe(0)
})
