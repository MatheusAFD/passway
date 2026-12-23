import { DayOffDialog } from '@/modules/study-plan/components/day-off-dialog'
import { formatDayHeading, formatDuration } from '@/modules/study-plan/utils/format'
import { getTodayInSaoPaulo } from '@/modules/study-plan/utils/routine'
import { useStudyExtra } from '@/modules/study-session/hooks/use-study-extra'
import type { TutorEventTutorProposal } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { toExtraMinutes } from '../utils/extra-minutes'

interface AssistantProposalProps {
  proposal: TutorEventTutorProposal
  onDismiss: () => void
  onLeave: () => void
}

export function AssistantProposal({ proposal, onDismiss, onLeave }: AssistantProposalProps) {
  const [isDayOffTaken, setIsDayOffTaken] = useState(false)
  const { studyExtra, isPending, isError } = useStudyExtra({ onOpen: onLeave })
  const today = getTodayInSaoPaulo()
  const { date, topicSlug, topicName } = proposal
  const minutes = toExtraMinutes(proposal.minutes)

  if (isDayOffTaken) {
    return (
      <output className="block rounded-lg border p-3 text-sm">
        Folga marcada. Dá para desfazer em{' '}
        <Link to="/study-plan" onClick={onLeave} className="underline underline-offset-4">
          sua semana
        </Link>
        .
      </output>
    )
  }

  return (
    <section
      aria-label="Sugestão do assistente"
      className="space-y-3 rounded-lg border p-3 text-sm"
    >
      <p className="font-medium">
        {date
          ? `Folga: ${formatDayHeading(date, today)}`
          : `Estudar agora: ${topicName}, ${formatDuration(minutes)}`}
      </p>
      <div className="flex flex-wrap gap-2">
        {date && (
          <DayOffDialog date={date} today={today} onConfirm={() => setIsDayOffTaken(true)}>
            <Button size="sm">Ver como fica</Button>
          </DayOffDialog>
        )}
        {topicSlug && (
          <Button size="sm" disabled={isPending} onClick={() => studyExtra({ topicSlug, minutes })}>
            Começar
          </Button>
        )}
        <Button variant="ghost" size="sm" onClick={onDismiss}>
          Agora não
        </Button>
      </div>
      {isError && (
        <p role="alert" className="text-destructive">
          Não deu para começar. Tente de novo em instantes.
        </p>
      )}
    </section>
  )
}
