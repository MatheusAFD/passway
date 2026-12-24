import { type Page, expect, test } from '@playwright/test'
import { signIn } from './support/auth'
import {
  type UploadMockOptions,
  addedName,
  mockExamNoticeUpload,
} from './support/exam-notice-upload-mock'
import { makeNoticePdf } from './support/notice-pdf'

const send = 'Envie o PDF do edital'
const choose = 'Qual é o seu cargo?'
const check = 'Confira antes de adicionar'

const getStep = (page: Page, name: string) => page.getByRole('heading', { name, exact: true })
const getFileInput = (page: Page) => page.getByLabel('Escolher o PDF do edital')
const getAdd = (page: Page) => page.getByRole('button', { name: 'Adicionar edital', exact: true })

async function openUpload(page: Page, options?: UploadMockOptions) {
  const calls = await mockExamNoticeUpload(page, options)
  await signIn(page)
  await page.goto('/exam-notices')
  await page.getByRole('link', { name: 'Adicionar edital' }).click()
  await expect(getStep(page, send)).toBeVisible()
  return calls
}

async function sendPdf(page: Page) {
  await getFileInput(page).setInputFiles(await makeNoticePdf(page))
  await expect(getStep(page, choose)).toBeVisible()
}

async function compare(page: Page) {
  await page.getByRole('radio', { name: /ANALISTA/ }).check()
  await page.getByRole('button', { name: 'Comparar com o que eu já estudo' }).click()
  await expect(getStep(page, check)).toBeVisible()
}

async function fillRules(page: Page) {
  await page.getByLabel('Banca', { exact: true }).fill('Banca de Exemplo')
  await page.getByLabel('Pontos que cada erro tira').fill('0,5')
}

async function decideLeftOut(page: Page) {
  const leftOut = page.getByRole('region', { name: /^Ficou de fora/ })
  await leftOut.getByRole('combobox', { name: 'Classificação' }).click()
  await page.getByRole('option', { name: 'Não é conteúdo da prova' }).click()
  await expect(leftOut.getByText('Tudo decidido.')).toBeVisible()
}

test('adds a notice from its pdf', async ({ page }) => {
  const calls = await openUpload(page)

  await sendPdf(page)
  expect(calls.uploadType).toBe('application/pdf')
  await compare(page)
  expect(calls.analysis).toEqual({
    positionNumber: 1,
    positionName: null,
    firstPage: null,
    lastPage: null,
  })

  await expect(page.getByText('2 iguais, 1 parecido, 1 novo, 1 ficou de fora')).toBeVisible()
  await expect(page.getByText('Não entrou, porque o edital diz')).toContainText('Atualidades')
  await expect(getAdd(page)).toBeDisabled()
  await expect(getAdd(page)).toHaveAccessibleDescription(
    'Falta decidir 1 item que ficou de fora, a banca e o desconto por resposta errada.',
  )

  await page.getByRole('button', { name: /^Parecidos \(1\)/ }).click()
  await expect(
    page.getByText('O que muda: Aqui cobra também a pontuação em textos oficiais.'),
  ).toBeVisible()
  await page.getByRole('button', { name: /^Iguais \(2\)/ }).click()
  await expect(page.getByText('4 Emprego do sinal indicativo de crase.')).toBeVisible()
  await page.getByRole('button', { name: /^Novos \(1\)/ }).click()
  await page.getByLabel('Nome do assunto novo').fill('Atos e poderes administrativos')

  await decideLeftOut(page)
  await fillRules(page)
  await page.getByLabel('Questões de Língua Portuguesa').fill('30')
  await expect(page.getByText('Total: 55 questões')).toBeVisible()
  await getAdd(page).click()

  await expect(page.getByRole('heading', { name: 'Edital adicionado' })).toBeFocused()
  expect(calls.confirmation).toMatchObject({
    rules: {
      board: 'Banca de Exemplo',
      durationMinutes: 240,
      officialDurationMinutes: 240,
      wrongAnswerPenalty: 0.5,
    },
    subjects: [
      {
        id: 's1',
        questionCount: 30,
        isQuestionCountEstimated: false,
        items: [
          { id: 'i1', topics: [{ match: 'Same', slug: 'crase' }] },
          { id: 'i2', topics: [{ match: 'Similar', slug: 'pontuacao' }] },
          { id: 'i3', isNotContent: true, topics: [] },
        ],
      },
      {
        id: 's2',
        isQuestionCountEstimated: true,
        items: [
          { id: 'i4', topics: [{ match: 'New', name: 'Atos e poderes administrativos' }] },
          { id: 'i5', topics: [{ match: 'Same', slug: 'licitacoes' }] },
        ],
      },
    ],
  })

  await page.getByRole('link', { name: 'Todos os editais', exact: true }).last().click()
  await expect(page.getByRole('link', { name: addedName })).toContainText('Só seu')
})

test('takes a subject out and brings it back', async ({ page }) => {
  await openUpload(page)
  await sendPdf(page)
  await compare(page)

  await page.getByRole('button', { name: 'Não é do meu cargo' }).click()
  await expect(page.getByText('Total: 25 questões')).toBeVisible()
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
  const refusal = 'Este PDF só tem imagens, sem texto para ler.'
  await openUpload(page, { refusal })

  await getFileInput(page).setInputFiles({
    name: 'foto.png',
    mimeType: 'image/png',
    buffer: Buffer.from('png'),
  })
  await expect(page.getByRole('alert').filter({ hasText: 'Envie um arquivo PDF.' })).toBeVisible()

  await getFileInput(page).setInputFiles(await makeNoticePdf(page))
  await expect(page.getByRole('alert').filter({ hasText: refusal })).toBeVisible()
  await expect(getStep(page, send)).toBeVisible()
})

test('asks for the name and the pages of a position that is not listed', async ({ page }) => {
  const calls = await openUpload(page, { hasNoPositions: true })
  await sendPdf(page)

  await expect(page.getByText('Não achei a lista de cargos neste PDF.')).toBeVisible()
  await page.getByRole('button', { name: 'Comparar com o que eu já estudo' }).click()
  await expect(page.getByText('Escreva o nome do cargo.')).toBeVisible()

  await page.getByLabel('Nome do cargo').fill('Analista')
  await page.getByLabel('Primeira página').fill('2')
  await page.getByLabel('Última página').fill('20')
  await page.getByRole('button', { name: 'Comparar com o que eu já estudo' }).click()
  await expect(page.getByText('Use um número de 1 a 12.')).toBeVisible()

  await page.getByLabel('Última página').fill('9')
  await page.getByRole('button', { name: 'Comparar com o que eu já estudo' }).click()
  await expect(getStep(page, check)).toBeVisible()
  expect(calls.analysis).toEqual({
    positionNumber: null,
    positionName: 'Analista',
    firstPage: 2,
    lastPage: 9,
  })
})

test('removes a notice the person added', async ({ page }) => {
  await mockExamNoticeUpload(page, { hasOwnNotice: true })
  await signIn(page)
  await page.goto('/exam-notices')
  await page.getByRole('link', { name: addedName }).click()
  await page.getByRole('button', { name: /^Língua Portuguesa/ }).waitFor()
  await expect(page.getByText('estimado')).toBeVisible()

  await page.getByRole('button', { name: 'Remover edital' }).click()
  await expect(page.getByRole('dialog')).toContainText('continuam guardados')
  await page.getByRole('button', { name: 'Remover', exact: true }).click()

  await expect(page).toHaveURL('/exam-notices')
  await expect(page.getByRole('link', { name: addedName })).toBeHidden()
})

test('fits a phone', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 })
  await mockExamNoticeUpload(page)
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
