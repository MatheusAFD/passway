import { describeSessionTitle } from '@/modules/study-plan/utils/sessions'
import type { StudySessionDetailsResponse } from '@repo/api-types'

export function describeSession({
  kind,
  topicName,
  questions,
}: Pick<StudySessionDetailsResponse, 'kind' | 'topicName' | 'questions'>): string {
  return describeSessionTitle({
    kind,
    topicName,
    practiceMode: questions.length > 0 ? 'Wrong' : null,
  })
}
