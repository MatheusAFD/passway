import type { AddedExamNoticeResponse, NoticeReviewResponse } from '@repo/api-types'
import { useMemo, useReducer } from 'react'
import { buildConfirmation, describeMissing } from '../utils/confirmation'
import { indexKnownTopics } from '../utils/known-topics'
import { buildReviewState, formatSummary, reviewReducer } from '../utils/review'
import { CheckFooter } from './check-footer'
import { LeftOutSection } from './left-out-section'
import { MatchGroup } from './match-group'
import { QuestionsSection } from './questions-section'
import { RulesSection } from './rules-section'
import { UnclearSubject } from './unclear-subject'

interface CheckStepProps {
  review: NoticeReviewResponse
  onAdded: (notice: AddedExamNoticeResponse) => void
  onChangePosition: () => void
}

const listFormatter = new Intl.ListFormat('pt-BR')

export function CheckStep({ review, onAdded, onChangePosition }: CheckStepProps) {
  const [state, dispatch] = useReducer(reviewReducer, review, buildReviewState)
  const knownTopics = useMemo(() => indexKnownTopics(review.knownTopics), [review.knownTopics])
  const shared = { subjects: state.subjects, knownTopics, dispatch }

  return (
    <div className="space-y-6">
      <div className="space-y-1">
        <p className="font-medium">{review.positionName}</p>
        <p className="text-sm text-muted-foreground tabular-nums">
          {formatSummary(state.subjects)}
        </p>
        {review.skippedSubjects.length > 0 && (
          <p className="text-sm text-muted-foreground">
            {`Não entrou, porque o edital diz que é de outros cargos ou só da prova discursiva: ${listFormatter.format(review.skippedSubjects)}.`}
          </p>
        )}
      </div>

      {state.subjects
        .filter(({ isConditionUnclear }) => isConditionUnclear)
        .map((subject) => (
          <UnclearSubject key={subject.id} subject={subject} dispatch={dispatch} />
        ))}

      <div className="space-y-3">
        <LeftOutSection {...shared} />
        <MatchGroup group="Same" {...shared} />
        <MatchGroup group="Similar" {...shared} />
        <MatchGroup group="New" {...shared} />
      </div>

      <RulesSection rules={state.rules} found={review.rules} dispatch={dispatch} />
      <QuestionsSection subjects={state.subjects} dispatch={dispatch} />

      <CheckFooter
        missing={describeMissing(state)}
        buildRequest={() => buildConfirmation(review.id, state)}
        onAdded={onAdded}
        onChangePosition={onChangePosition}
      />
    </div>
  )
}
