import type { StudySessionDetailsResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent } from '@repo/ui/components/card'
import { useStartStudySession } from '../hooks/use-start-study-session'

interface StudySessionStartProps {
  session: Pick<StudySessionDetailsResponse, 'id'>
}

export function StudySessionStart({ session: { id } }: StudySessionStartProps) {
  const startSession = useStartStudySession()

  return (
    <Card>
      <CardContent className="space-y-4 pt-5">
        <p>Primeiro você lê sobre o assunto, depois responde algumas questões dele.</p>
        <Button
          disabled={startSession.isPending}
          onClick={() => startSession.mutate({ path: { id } })}
        >
          Começar
        </Button>
        {startSession.isError && (
          <p role="alert" className="text-sm text-destructive">
            Não deu para começar. Tente de novo em instantes.
          </p>
        )}
      </CardContent>
    </Card>
  )
}
