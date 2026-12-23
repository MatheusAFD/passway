import type { StudySessionDetailsResponse } from '@repo/api-types'
import { ProgressBar } from '@repo/ui/components/progress-bar'
import { useState } from 'react'
import { findNextQuestion, summarizeAnswers } from '../utils/progress'
import { StudySessionQuestion } from './study-session-question'
import { StudySessionReading } from './study-session-reading'
import { StudySessionSummary } from './study-session-summary'

interface StartedStudySessionProps {
  session: StudySessionDetailsResponse
}

export function StartedStudySession({ session }: StartedStudySessionProps) {
  const { id, isCompleted, readingMinutes, questions } = session
  const { answered, total } = summarizeAnswers(session)
  const [isReading, setIsReading] = useState(!isCompleted && answered === 0 && !!readingMinutes)
  const [position, setPosition] = useState(
    isCompleted ? undefined : findNextQuestion(session)?.position,
  )
  const current = questions.find((question) => question.position === position)

  function goToNext() {
    setPosition(findNextQuestion(session, position)?.position)
  }

  if (isReading && readingMinutes) {
    return (
      <StudySessionReading
        session={session}
        readingMinutes={readingMinutes}
        onFinish={() => setIsReading(false)}
      />
    )
  }

  if (!current) return <StudySessionSummary session={session} onAnswerRest={goToNext} />

  const isLast = questions.every(
    ({ position: other, result }) => other === position || result !== null,
  )

  return (
    <div className="space-y-4">
      <div className="space-y-2">
        <p className="text-sm text-muted-foreground tabular-nums">
          {`${answered} de ${total} respondidas`}
        </p>
        <ProgressBar share={answered / total} />
      </div>
      <StudySessionQuestion
        key={current.position}
        sessionId={id}
        question={current.question}
        isLast={isLast}
        onNext={goToNext}
      />
    </div>
  )
}
