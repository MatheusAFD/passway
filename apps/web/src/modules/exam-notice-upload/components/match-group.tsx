import { Card } from '@repo/ui/components/card'
import { DisclosureButton, DisclosureContent } from '@repo/ui/components/disclosure'
import { type Dispatch, useId, useMemo, useState } from 'react'
import type { KnownTopics } from '../utils/known-topics'
import { type ReviewAction, type ReviewSubject, type RowGroup, groupRows } from '../utils/review'
import { SubjectRows } from './subject-rows'

interface MatchGroupProps {
  group: Exclude<RowGroup, 'left-out'>
  subjects: ReviewSubject[]
  knownTopics: KnownTopics
  dispatch: Dispatch<ReviewAction>
}

const groupTexts = {
  Same: { title: 'Iguais', description: 'O que você estudar aqui conta para as duas provas.' },
  Similar: { title: 'Parecidos', description: 'Têm diferença, então entram à parte.' },
  New: { title: 'Novos', description: 'Ainda não estavam em nenhum edital. Confira os nomes.' },
}

export function MatchGroup({ group, subjects, knownTopics, dispatch }: MatchGroupProps) {
  const contentId = useId()
  const [isOpen, setIsOpen] = useState(false)
  const grouped = useMemo(() => groupRows(subjects, group), [subjects, group])
  const total = grouped.reduce((sum, { entries }) => sum + entries.length, 0)
  const { title, description } = groupTexts[group]

  if (total === 0) return null

  return (
    <Card className="overflow-hidden">
      <h3>
        <DisclosureButton
          isOpen={isOpen}
          aria-controls={contentId}
          onClick={() => setIsOpen(!isOpen)}
          className="min-h-16 w-full gap-3 rounded-none px-5 py-3 -outline-offset-2"
        >
          <span className="flex min-w-0 flex-col">
            <span className="font-medium">{`${title} (${total})`}</span>
            <span className="text-sm text-muted-foreground">{description}</span>
          </span>
        </DisclosureButton>
      </h3>
      <DisclosureContent id={contentId} isOpen={isOpen}>
        <SubjectRows subjects={grouped} knownTopics={knownTopics} dispatch={dispatch} />
      </DisclosureContent>
    </Card>
  )
}
