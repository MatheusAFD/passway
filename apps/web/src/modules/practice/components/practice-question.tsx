import type { PracticeQuestionResponse } from '@repo/api-types'
import { useSubmitAnswer } from '../hooks/use-submit-answer'
import { QuestionCard } from './question-card'

interface PracticeQuestionProps {
  question: PracticeQuestionResponse
  focusOnMount: boolean
  onNext: () => void
}

export function PracticeQuestion(props: PracticeQuestionProps) {
  const submitAnswer = useSubmitAnswer()

  return <QuestionCard submitAnswer={submitAnswer} {...props} />
}
