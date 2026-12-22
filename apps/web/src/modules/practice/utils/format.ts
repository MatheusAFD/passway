import type { QuestionType } from '@repo/api-types'

interface Accuracy {
  answered: number
  correct: number
}

const percentFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  maximumFractionDigits: 0,
})

const trueFalseLabels: Record<string, string> = { C: 'Certo', E: 'Errado' }

export function formatAccuracy({ answered, correct }: Accuracy): string {
  if (answered === 0) return 'ainda sem respostas'

  const noun = answered === 1 ? 'certa' : 'certas'
  // Rounded down so that a single mistake never shows as 100%.
  const share = Math.floor((correct * 100) / answered) / 100
  return `${correct} de ${answered} ${noun} · ${percentFormatter.format(share)}`
}

export function formatChoice(type: QuestionType, choice: string): string {
  return type === 'TrueFalse' ? (trueFalseLabels[choice] ?? choice) : `letra ${choice}`
}
