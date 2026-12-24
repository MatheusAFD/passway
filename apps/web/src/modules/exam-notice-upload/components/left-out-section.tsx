import { Card } from '@repo/ui/components/card'
import { TriangleAlert } from '@repo/ui/components/icons'
import { type Dispatch, useId, useMemo } from 'react'
import type { KnownTopics } from '../utils/known-topics'
import { type ReviewAction, type ReviewSubject, groupRows } from '../utils/review'
import { SubjectRows } from './subject-rows'

interface LeftOutSectionProps {
  subjects: ReviewSubject[]
  knownTopics: KnownTopics
  dispatch: Dispatch<ReviewAction>
}

export function LeftOutSection({ subjects, knownTopics, dispatch }: LeftOutSectionProps) {
  const headingId = useId()
  const grouped = useMemo(() => groupRows(subjects, 'left-out'), [subjects])
  const entries = grouped.flatMap(({ subject, entries }) =>
    entries.map(({ row }) => ({ row, isSkipped: subject.isSkipped })),
  )
  const pending = entries.filter(
    ({ row, isSkipped }) => !isSkipped && row.choice.kind === 'undecided',
  ).length

  if (entries.length === 0) return null

  return (
    <section aria-labelledby={headingId}>
      <Card className="overflow-hidden border-light">
        <div className="flex gap-3 bg-light-soft px-5 py-4">
          <TriangleAlert aria-hidden="true" className="mt-0.5 size-5 shrink-0" />
          <div>
            <h3 id={headingId} className="font-medium">{`Ficou de fora (${entries.length})`}</h3>
            <p className="text-sm text-muted-foreground">
              {pending > 0 ? `Diga o que é cada item. Falta decidir ${pending}.` : 'Tudo decidido.'}
            </p>
          </div>
        </div>
        <SubjectRows subjects={grouped} knownTopics={knownTopics} dispatch={dispatch} />
      </Card>
    </section>
  )
}
