import { formatQuestionCount } from '@/common/utils/format'
import { formatDuration } from '@/modules/study-plan/utils/format'
import type { FullExamOptionResponse, ShortExamOptionResponse } from '@repo/api-types'
import { formatPenalty } from './format'

export function describeFullExam({
  questionCount,
  durationMinutes,
  officialDurationMinutes,
  wrongAnswerPenalty,
  unusableCount,
  answeredCount,
}: Omit<FullExamOptionResponse, 'examNoticeSlug' | 'name' | 'isChosen'>): string[] {
  return [
    [
      formatQuestionCount(questionCount),
      formatDuration(durationMinutes),
      formatPenalty(wrongAnswerPenalty),
    ].join(' · '),
    officialDurationMinutes &&
      `No dia eram ${formatDuration(officialDurationMinutes)}, contando a discursiva, que não está aqui.`,
    unusableCount > 0 && `${formatQuestionCount(unusableCount)} de fora, porque depende de figura.`,
    answeredCount > 0 &&
      `Você já respondeu ${answeredCount} destas questões, então a nota pode sair maior.`,
  ].filter((detail) => typeof detail === 'string')
}

export function describeShortExam({
  durationMinutes,
  scarceSubjects,
}: Pick<ShortExamOptionResponse, 'durationMinutes' | 'scarceSubjects'>): string[] {
  const duration = formatDuration(durationMinutes)
  if (scarceSubjects.length === 0) return [duration]
  return [duration, `Faltam questões de ${scarceSubjects.join(', ')}. Outras matérias completam.`]
}

export function describeSubmission(blankCount: number, failedCount: number): string {
  const blank =
    blankCount === 0
      ? 'Você respondeu tudo.'
      : `Você deixou ${formatQuestionCount(blankCount)} em branco.`
  const failed =
    failedCount === 0
      ? ''
      : ` ${formatQuestionCount(failedCount)} sem salvar: volte e salve de novo.`
  return `${blank}${failed} Depois de entregar, não dá para mudar.`
}
