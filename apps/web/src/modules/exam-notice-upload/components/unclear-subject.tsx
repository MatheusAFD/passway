import { Button } from '@repo/ui/components/button'
import { Card } from '@repo/ui/components/card'
import { type Dispatch, useId } from 'react'
import type { ReviewAction, ReviewSubject } from '../utils/review'

interface UnclearSubjectProps {
  subject: ReviewSubject
  dispatch: Dispatch<ReviewAction>
}

export function UnclearSubject({
  subject: { id, name, isSkipped },
  dispatch,
}: UnclearSubjectProps) {
  const nameId = useId()

  return (
    <Card className="flex flex-col gap-3 border-light bg-light-soft px-5 py-4 sm:flex-row sm:items-center sm:justify-between">
      <div className="text-sm">
        <p id={nameId} className="font-medium">
          {name}
        </p>
        <p className="text-muted-foreground">
          {isSkipped
            ? 'Ficou fora da sua prova.'
            : 'O edital diz que esta matéria pode não ser para o seu cargo. Confira.'}
        </p>
      </div>
      <Button
        variant="outline"
        size="sm"
        aria-describedby={nameId}
        className="shrink-0"
        onClick={() => dispatch({ type: 'skip-subject', subjectId: id, isSkipped: !isSkipped })}
      >
        {isSkipped ? 'Desfazer' : 'Não é do meu cargo'}
      </Button>
    </Card>
  )
}
