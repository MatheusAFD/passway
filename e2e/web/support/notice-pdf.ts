import type { Page } from '@playwright/test'

const cover = '<p>CONCURSO PÚBLICO 2027</p><div style="break-after: page"></div>'

const notice = [
  'ÓRGÃO DE EXEMPLO (ODE)',
  'As provas terão a duração de 4 horas',
  '15 DOS OBJETOS DE AVALIAÇÃO',
  'CONHECIMENTOS BÁSICOS',
  'LÍNGUA PORTUGUESA: 1 Crase. 2 Pontuação. 3 Coesão textual.',
  'ATUALIDADES (SOMENTE PARA A PROVA DISCURSIVA): 1 Temas.',
  'CONHECIMENTOS ESPECÍFICOS',
  'CARGO 1: ANALISTA',
  'DIREITO ADMINISTRATIVO (APENAS PARA NÍVEL SUPERIOR): 1 Atos administrativos. 2 Licitações.',
  'CARGO 2: TÉCNICO',
  'ARQUIVOLOGIA: 1 Protocolo.',
]

const noticeWithoutPositions = [
  'ÓRGÃO DE EXEMPLO (ODE)',
  'LÍNGUA PORTUGUESA: 1 Crase. 2 Pontuação. 3 Coesão textual.',
]

export const makeNoticePdf = (page: Page) => printPdf(page, notice, cover)

export const makeNoticePdfWithoutPositions = (page: Page) =>
  printPdf(page, noticeWithoutPositions, cover)

export const makePdfWithoutText = (page: Page) => printPdf(page, [])

async function printPdf(page: Page, lines: string[], before = '') {
  const printer = await page.context().newPage()
  await printer.setContent(
    `<meta charset="utf-8">${before}${lines.map((line) => `<p>${line}</p>`).join('')}`,
  )
  const buffer = await printer.pdf({ format: 'A4' })
  await printer.close()
  return { name: 'edital-de-exemplo.pdf', mimeType: 'application/pdf', buffer }
}
