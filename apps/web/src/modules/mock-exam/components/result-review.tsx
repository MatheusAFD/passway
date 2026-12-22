import type { MockExamPassageResponse, MockExamQuestionResultResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { useState } from 'react'
import { ReviewedQuestion } from './reviewed-question'

type ReviewFilter = 'Wrong' | 'Blank' | 'All'

interface ResultReviewProps {
  questions: MockExamQuestionResultResponse[]
  passages: MockExamPassageResponse[]
}

export function ResultReview({ questions, passages }: ResultReviewProps) {
  const wrong = questions.filter(({ outcome }) => outcome === 'Wrong')
  const blank = questions.filter(({ outcome }) => outcome === 'Blank')
  const [filter, setFilter] = useState<ReviewFilter>(wrong.length > 0 ? 'Wrong' : 'All')
  const filters = [
    { value: 'Wrong', label: 'Erradas', questions: wrong },
    { value: 'Blank', label: 'Em branco', questions: blank },
    { value: 'All', label: 'Todas', questions },
  ] as const
  const shown = filters.find(({ value }) => value === filter)?.questions ?? questions

  return (
    <section aria-labelledby="review-title" className="space-y-4">
      <h2 id="review-title" className="font-semibold">
        Rever questões
      </h2>
      <div className="flex flex-wrap gap-2">
        {filters.map(({ value, label, questions: { length } }) => (
          <Button
            key={value}
            variant={value === filter ? 'default' : 'outline'}
            size="sm"
            aria-pressed={value === filter}
            disabled={length === 0}
            onClick={() => setFilter(value)}
          >
            {`${label} (${length})`}
          </Button>
        ))}
      </div>
      {shown.map((question) => (
        <ReviewedQuestion
          key={question.position}
          question={question}
          passage={passages.find(({ id }) => id === question.passageId)?.text}
        />
      ))}
    </section>
  )
}
