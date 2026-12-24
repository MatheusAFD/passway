import { type Dispatch, memo } from 'react'
import type { KnownTopics } from '../utils/known-topics'
import type { ReviewAction, groupRows } from '../utils/review'
import { MatchRow } from './match-row'

interface SubjectRowsProps {
  subjects: ReturnType<typeof groupRows>
  knownTopics: KnownTopics
  dispatch: Dispatch<ReviewAction>
}

function SubjectRowsContent({ subjects, knownTopics, dispatch }: SubjectRowsProps) {
  return subjects.map(({ subject, entries }) => (
    <div key={subject.id}>
      <h4 className="border-y bg-muted/60 px-5 py-2 text-xs font-semibold tracking-wide text-muted-foreground uppercase">
        {subject.name}
      </h4>
      <ul className="divide-y">
        {entries.map(({ item, row }) => (
          <MatchRow
            key={row.key}
            item={item}
            row={row}
            subjectId={subject.id}
            isSkipped={subject.isSkipped}
            knownTopics={knownTopics}
            dispatch={dispatch}
          />
        ))}
      </ul>
    </div>
  ))
}

export const SubjectRows = memo(SubjectRowsContent)
