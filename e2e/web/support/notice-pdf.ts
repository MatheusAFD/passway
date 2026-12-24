import type { Page } from '@playwright/test'

const lines = [
  'ÓRGÃO DE EXEMPLO (ODE)',
  'CONCURSO PÚBLICO 2027',
  'As provas terão a duração de 4 horas',
  '15 DOS OBJETOS DE AVALIAÇÃO',
  'CONHECIMENTOS BÁSICOS',
  'LÍNGUA PORTUGUESA: 1 Crase. 2 Pontuação. 3 Coesão textual.',
  'ATUALIDADES (SOMENTE PARA A PROVA DISCURSIVA): 1 Temas.',
  'CONHECIMENTOS ESPECÍFICOS',
  'CARGO 1: ANALISTA',
  'DIREITO ADMINISTRATIVO: 1 Atos administrativos. 2 Licitações.',
  'CARGO 2: TÉCNICO',
  'ARQUIVOLOGIA: 1 Protocolo.',
]

export async function makeNoticePdf(page: Page) {
  const printer = await page.context().newPage()
  await printer.setContent(
    `<meta charset="utf-8">${lines.map((line) => `<p>${line}</p>`).join('')}`,
  )
  const buffer = await printer.pdf({ format: 'A4' })
  await printer.close()
  return { name: 'edital-de-exemplo.pdf', mimeType: 'application/pdf', buffer }
}
