import { QuestionCard } from '@/modules/practice/components/question-card'
import type { PracticeQuestionResponse } from '@repo/api-types'
import { useAnswerSessionQuestion } from '../hooks/use-answer-session-question'

interface StudySessionQuestionProps {
  sessionId: string
  question: PracticeQuestionResponse
  isLast: boolean
  onNext: () => void
}

export function StudySessionQuestion({
  sessionId,
  question,
  isLast,
  onNext,
}: StudySessionQuestionProps) {
  const submitAnswer = useAnswerSessionQuestion({ sessionId })

  return (
    <QuestionCard
      question={question}
      submitAnswer={submitAnswer}
      focusOnMount
      canSkip={!isLast}
      nextLabel={isLast ? 'Terminar' : 'Próxima'}
      onNext={onNext}
    />
  )
}
