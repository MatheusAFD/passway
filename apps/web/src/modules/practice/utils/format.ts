import { formatScoreShare } from '@/common/utils/format'
import type { QuestionType } from '@repo/api-types'

interface Accuracy {
  answered: number
  correct: number
}

const trueFalseLabels: Record<string, string> = { C: 'Certo', E: 'Errado' }

export function formatCorrectCount({ answered, correct }: Accuracy): string {
  return `${correct} de ${answered} ${answered === 1 ? 'certa' : 'certas'}`
}

export function formatAccuracy({ answered, correct }: Accuracy): string {
  if (answered === 0) return 'ainda sem respostas'

  return `${formatCorrectCount({ answered, correct })} · ${formatScoreShare(correct, answered)}`
}

export function formatChoice(type: QuestionType, choice: string): string {
  return type === 'TrueFalse' ? (trueFalseLabels[choice] ?? choice) : `letra ${choice}`
}
