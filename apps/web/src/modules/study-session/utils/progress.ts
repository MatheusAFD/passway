import type { StudySessionQuestionResponse } from '@repo/api-types'

interface SessionQuestions {
  questions: Pick<StudySessionQuestionResponse, 'position' | 'result'>[]
}

export function findNextQuestion({ questions }: SessionQuestions, currentPosition = 0) {
  const unanswered = questions.filter(({ result }) => result === null)
  return unanswered.find(({ position }) => position > currentPosition) ?? unanswered[0]
}

export function summarizeAnswers({ questions }: SessionQuestions) {
  return {
    total: questions.length,
    answered: questions.filter(({ result }) => result !== null).length,
    correct: questions.filter(({ result }) => result?.isCorrect).length,
  }
}

export function describeResult({
  total,
  answered,
  correct,
}: ReturnType<typeof summarizeAnswers>): string {
  if (total === 0) return 'Bom trabalho. A leitura também conta.'
  if (answered === 0) return 'Nenhuma questão respondida desta vez.'
  return `Você acertou ${correct} de ${answered}.`
}
