import type { AnalyzeExamNoticeRequest } from '@repo/api-types'
import { isWholeNumber, parseDecimal } from './rules'

export const OTHER_POSITION = 'other'

export interface PositionForm {
  choice: string
  name: string
  firstPage: string
  lastPage: string
}

export type PositionErrors = Partial<Record<keyof PositionForm, string>>

export function checkPosition(
  { choice, name, firstPage, lastPage }: PositionForm,
  pageCount: number,
): { request: AnalyzeExamNoticeRequest } | { errors: PositionErrors } {
  if (!choice) return { errors: { choice: 'Escolha o seu cargo.' } }

  if (choice !== OTHER_POSITION) {
    return {
      request: {
        positionNumber: Number(choice),
        positionName: null,
        firstPage: null,
        lastPage: null,
      },
    }
  }

  const first = parseDecimal(firstPage)
  const last = parseDecimal(lastPage)
  const positionName = name.trim()
  const errors: PositionErrors = {}
  const wrongPage = `Use um número de 1 a ${pageCount}.`

  if (positionName.length < 2) errors.name = 'Escreva o nome do cargo.'
  if (!isWholeNumber(first, 1, pageCount)) errors.firstPage = wrongPage
  if (!isWholeNumber(last, 1, pageCount)) errors.lastPage = wrongPage
  else if (first !== null && last < first) {
    errors.lastPage = 'A última página vem depois da primeira.'
  }

  if (Object.keys(errors).length > 0) return { errors }
  return { request: { positionNumber: null, positionName, firstPage: first, lastPage: last } }
}
