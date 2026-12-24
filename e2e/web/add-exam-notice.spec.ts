import { type Page, expect, test } from '@playwright/test'
import { signIn } from './support/auth'
import {
  makeNoticePdf,
  makeNoticePdfWithoutPositions,
  makePdfWithoutText,
} from './support/notice-pdf'

const send = 'Envie o PDF do edital'
const choose = 'Qual é o seu cargo?'
const check = 'Confira antes de adicionar'
const addedName = 'ODE 2027: Analista'

const getStep = (page: Page, name: string) => page.getByRole('heading', { name, exact: true })
const getFileInput = (page: Page) => page.getByLabel('Escolher o PDF do edital')
const getAdd = (page: Page) => page.getByRole('button', { name: 'Adicionar edital', exact: true })

async function openUpload(page: Page) {
  await signIn(page)
  await page.goto('/exam-notices')
  await page.getByRole('link', { name: 'Adicionar edital' }).click()
  await expect(getStep(page, send)).toBeVisible()
}

async function sendPdf(page: Page, makePdf = makeNoticePdf) {
  await getFileInput(page).setInputFiles(await makePdf(page))
  await expect(getStep(page, choose)).toBeVisible()
}

async function compare(page: Page) {
  await page.getByRole('radio', { name: /Analista/ }).check()
  await page.getByRole('button', { name: 'Comparar com o que eu já estudo' }).click()
  await expect(getStep(page, check)).toBeVisible()
}

async function fillQuestions(page: Page) {
  await page.getByLabel('Questões de Língua Portuguesa').fill('30')
  await page.getByLabel('Questões de Direito Administrativo').fill('20')
}

async function fillRules(page: Page) {
  await page.getByLabel('Nome da prova').fill(addedName)
  await page.getByLabel('Órgão').fill('Órgão de Exemplo')
  await page.getByLabel('Ano', { exact: true }).fill('2027')
  await page.getByLabel('Banca', { exact: true }).fill('Banca de Exemplo')
  await page.getByLabel('Pontos que cada erro tira').fill('0,5')
  await fillQuestions(page)
}

async function decideLeftOut(page: Page) {
  const leftOut = page.getByRole('region', { name: /^Ficou de fora/ })
  await leftOut.getByRole('combobox', { name: 'Classificação' }).click()
  await page.getByRole('option', { name: 'Não é conteúdo da prova' }).click()
  await expect(leftOut.getByText('Tudo decidido.')).toBeVisible()
}

async function addNotice(page: Page) {
  await openUpload(page)
  await sendPdf(page)
  await compare(page)
  await decideLeftOut(page)
  await fillRules(page)
  await getAdd(page).click()
  await expect(page.getByRole('heading', { name: 'Edital adicionado' })).toBeFocused()
}

test('adds a notice from its pdf', async ({ page }) => {
  await openUpload(page)
  await sendPdf(page)
  await compare(page)

  await expect(page.getByText('2 iguais, 1 parecido, 1 novo, 1 ficou de fora')).toBeVisible()
  await page.getByRole('button', { name: /^Não entraram \(1\).*Atualidades/ }).click()
  await expect(page.getByText('1 Temas.')).toBeVisible()
  await expect(getAdd(page)).toBeDisabled()
  await expect(getAdd(page)).toHaveAccessibleDescription(/^Falta decidir 1 item que ficou de fora/)

  await page.getByRole('button', { name: /^Parecidos \(1\)/ }).click()
  await expect(page.getByText('O que muda: Pede mais prática.')).toBeVisible()
  await page.getByRole('button', { name: /^Novos \(1\)/ }).click()
  await page.getByLabel('Nome do assunto novo').fill('Atos e poderes administrativos')

  await decideLeftOut(page)
  await fillRules(page)
  await expect(page.getByText('Total: 50 questões')).toBeVisible()
  await getAdd(page).click()

  await expect(page.getByRole('heading', { name: 'Edital adicionado' })).toBeFocused()
  await page.getByRole('link', { name: 'Todos os editais', exact: true }).last().click()
  const added = page.getByRole('link', { name: addedName })
  await expect(added).toContainText('Só seu')
  await added.click()

  await expect(page.getByText('Você está estudando este edital')).toBeVisible()
  await page.goto('/practice')
  const administrative = page.getByRole('region', { name: 'Direito Administrativo' })
  await administrative.getByRole('button', { name: 'Direito Administrativo' }).click()
  await expect(administrative.getByText('Atos e poderes administrativos')).toBeVisible()
})

test('keeps an added notice from everybody else', async ({ page, browser }) => {
  await addNotice(page)
  await page.getByRole('link', { name: 'Todos os editais', exact: true }).last().click()
  await page.getByRole('link', { name: addedName }).click()
  await expect(page.getByRole('button', { name: 'Remover edital' })).toBeVisible()

  const stranger = await browser.newPage()
  await signIn(stranger)
  await stranger.goto(page.url())
  await expect(stranger.getByText('Não achamos este edital')).toBeVisible()
  await expect(stranger.getByText(addedName)).toHaveCount(0)
  await stranger.goto('/exam-notices')
  await expect(stranger.getByRole('link', { name: /Exemplo: Analista/ })).toBeVisible()
  await expect(stranger.getByRole('link', { name: addedName })).toHaveCount(0)
  await stranger.close()
})

test('takes a subject out and brings it back', async ({ page }) => {
  await openUpload(page)
  await sendPdf(page)
  await compare(page)
  await fillQuestions(page)

  await page.getByRole('button', { name: 'Não é do meu cargo' }).click()
  await expect(page.getByText('Total: 30 questões')).toBeVisible()
  await page.getByRole('button', { name: 'Desfazer' }).click()
  await expect(page.getByText('Total: 50 questões')).toBeVisible()
})

test('keeps the draft after a reload and discards it', async ({ page }) => {
  await openUpload(page)
  await sendPdf(page)

  await page.reload()
  await expect(getStep(page, choose)).toBeVisible()
  await page.getByRole('button', { name: 'Enviar outro PDF' }).click()
  await page.getByRole('button', { name: 'Continuar com o PDF anterior' }).click()
  await compare(page)
  await page.reload()
  await expect(getStep(page, check)).toBeVisible()

  await page.getByLabel('Banca', { exact: true }).fill('Outra banca')
  await page.getByRole('button', { name: 'Trocar de cargo' }).click()
  await expect(getStep(page, choose)).toBeFocused()
  await page.getByRole('button', { name: 'Voltar para a conferência' }).click()
  await expect(page.getByLabel('Banca', { exact: true })).toHaveValue('Outra banca')

  await page.getByRole('button', { name: 'Descartar' }).click()
  await page.getByRole('button', { name: 'Descartar edital' }).click()
  await expect(getStep(page, send)).toBeVisible()
})

test('explains a file that cannot be used', async ({ page }) => {
  await openUpload(page)

  await getFileInput(page).setInputFiles({
    name: 'foto.png',
    mimeType: 'image/png',
    buffer: Buffer.from('png'),
  })
  await expect(page.getByRole('alert').filter({ hasText: 'Envie um arquivo PDF.' })).toBeVisible()

  await getFileInput(page).setInputFiles(await makePdfWithoutText(page))
  await expect(
    page.getByRole('alert').filter({ hasText: 'Este PDF só tem imagens, sem texto para ler.' }),
  ).toBeVisible()
  await expect(getStep(page, send)).toBeVisible()
})

test('asks for the name and the pages of a position that is not listed', async ({ page }) => {
  await openUpload(page)
  await sendPdf(page, makeNoticePdfWithoutPositions)

  await expect(page.getByText('Não achei a lista de cargos neste PDF.')).toBeVisible()
  await page.getByRole('button', { name: 'Comparar com o que eu já estudo' }).click()
  await expect(page.getByText('Escreva o nome do cargo.')).toBeVisible()

  await page.getByLabel('Nome do cargo').fill('Analista')
  await page.getByLabel('Primeira página').fill('2')
  await page.getByLabel('Última página').fill('20')
  await page.getByRole('button', { name: 'Comparar com o que eu já estudo' }).click()
  await expect(page.getByText('Use um número de 1 a 2.')).toBeVisible()

  await page.getByLabel('Última página').fill('2')
  await page.getByRole('button', { name: 'Comparar com o que eu já estudo' }).click()
  await expect(getStep(page, check)).toBeVisible()
  await expect(page.getByText('Analista', { exact: true })).toBeVisible()
})

test('removes a notice the person added', async ({ page }) => {
  await addNotice(page)
  await page.goto('/exam-notices')
  await page.getByRole('link', { name: addedName }).click()

  await page.getByRole('button', { name: 'Remover edital' }).click()
  await expect(page.getByRole('dialog')).toContainText('continuam guardados')
  await page.getByRole('button', { name: 'Remover', exact: true }).click()

  await expect(page).toHaveURL('/exam-notices')
  await expect(page.getByRole('link', { name: addedName })).toBeHidden()
})

test('fits a phone', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 })
  await signIn(page)
  await page.goto('/exam-notices/new')

  const expectNoSidewaysScroll = async () =>
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(375)

  await expect(getStep(page, send)).toBeVisible()
  await expectNoSidewaysScroll()
  await sendPdf(page)
  await expectNoSidewaysScroll()
  await compare(page)
  for (const name of [/^Iguais/, /^Parecidos/, /^Novos/]) {
    await page.getByRole('button', { name }).click()
  }
  await expectNoSidewaysScroll()
})
