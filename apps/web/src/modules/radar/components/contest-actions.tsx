import type { ContestDecision, RadarContestResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'

interface ContestActionsProps {
  contest: RadarContestResponse
  onDecide: (decision: ContestDecision | null) => void
}

export function ContestActions({ contest: { name, decision }, onDecide }: ContestActionsProps) {
  if (decision) {
    const label = decision === 'Interested' ? 'Remover interesse' : 'Trazer de volta'
    return (
      <Button
        variant="outline"
        size="sm"
        aria-label={`${label}: ${name}`}
        onClick={() => onDecide(null)}
        className="shrink-0 self-start sm:self-center"
      >
        {label}
      </Button>
    )
  }

  return (
    <div className="flex shrink-0 flex-wrap items-center gap-2">
      <Button
        variant="outline"
        size="sm"
        aria-label={`Tenho interesse: ${name}`}
        onClick={() => onDecide('Interested')}
      >
        Tenho interesse
      </Button>
      <Button
        variant="ghost"
        size="sm"
        aria-label={`Dispensar: ${name}`}
        onClick={() => onDecide('Dismissed')}
        className="text-muted-foreground"
      >
        Dispensar
      </Button>
    </div>
  )
}
