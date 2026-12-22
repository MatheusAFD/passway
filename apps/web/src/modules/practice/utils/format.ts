import { formatScoreShare } from '@/common/utils/format'
import type { QuestionType } from '@repo/api-types'

interface Accuracy {
  answered: number
  correct: number
}

const trueFalseLabels: Record<string, string> = { C: 'Certo', E: 'Errado' }

export function formatAccuracy({ answered, correct }: Accuracy): string {
  if (answered === 0) return 'ainda sem respostas'

  const noun = answered === 1 ? 'certa' : 'certas'
  return `${correct} de ${answered} ${noun} · ${formatScoreShare(correct, answered)}`
}

export function formatChoice(type: QuestionType, choice: string): string {
  return type === 'TrueFalse' ? (trueFalseLabels[choice] ?? choice) : `letra ${choice}`
}
