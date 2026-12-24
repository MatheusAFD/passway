import { Badge } from '@repo/ui/components/badge'
import { Card } from '@repo/ui/components/card'
import { type Dispatch, useId } from 'react'
import { hasValidQuestionCount, hasValidWeight } from '../utils/confirmation'
import {
  type ReviewAction,
  type ReviewSubject,
  countSubjectQuestions,
  isSubjectContent,
} from '../utils/review'
import { NumberField } from './number-field'

interface QuestionsSectionProps {
  subjects: ReviewSubject[]
  dispatch: Dispatch<ReviewAction>
}

export function QuestionsSection({ subjects, dispatch }: QuestionsSectionProps) {
  const headingId = useId()

  return (
    <section aria-labelledby={headingId} className="space-y-3">
      <h3 id={headingId} className="font-semibold">
        Questões por matéria
      </h3>
      <Card className="overflow-hidden">
        <ul className="divide-y">
          {subjects.map((subject) => (
            <li
              key={subject.id}
              className="flex flex-col gap-3 px-5 py-3.5 sm:flex-row sm:items-center sm:justify-between sm:gap-6"
            >
              <p className="flex min-w-0 flex-wrap items-center gap-2 text-sm font-medium">
                {subject.name}
                {subject.isQuestionCountEstimated && <Badge>estimado</Badge>}
              </p>
              {isSubjectContent(subject) ? (
                <div className="flex shrink-0 gap-4">
                  <NumberField
                    label="Questões"
                    subjectName={subject.name}
                    inputMode="numeric"
                    aria-invalid={!hasValidQuestionCount(subject)}
                    value={subject.questionCount}
                    onChange={(event) =>
                      dispatch({
                        type: 'set-questions',
                        subjectId: subject.id,
                        value: event.target.value,
                      })
                    }
                  />
                  <NumberField
                    label="Peso"
                    subjectName={subject.name}
                    inputMode="decimal"
                    aria-invalid={!hasValidWeight(subject)}
                    value={subject.weight}
                    onChange={(event) =>
                      dispatch({
                        type: 'set-weight',
                        subjectId: subject.id,
                        value: event.target.value,
                      })
                    }
                  />
                </div>
              ) : (
                <p className="text-sm text-muted-foreground">Fora da prova</p>
              )}
            </li>
          ))}
        </ul>
        <p className="border-t bg-muted/60 px-5 py-3 text-sm font-medium tabular-nums">
          {`Total: ${countSubjectQuestions(subjects)} questões`}
        </p>
      </Card>
    </section>
  )
}
