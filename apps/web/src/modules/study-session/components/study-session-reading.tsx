import { formatQuestionCount } from '@/common/utils/format'
import { useSetSessionCompleted } from '@/modules/study-plan/hooks/use-set-session-completed'
import { formatDuration } from '@/modules/study-plan/utils/format'
import type { StudySessionDetailsResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'

interface StudySessionReadingProps {
  session: StudySessionDetailsResponse
  readingMinutes: number
  onFinish: () => void
}

export function StudySessionReading({
  session: { id, kind, questions },
  readingMinutes,
  onFinish,
}: StudySessionReadingProps) {
  const setCompleted = useSetSessionCompleted()
  const hasQuestions = questions.length > 0

  return (
    <Card>
      <CardHeader>
        <h2 className="font-semibold">
          {`${kind === 'Study' ? 'Leia sobre o assunto' : 'Reveja suas anotações'} por uns ${formatDuration(readingMinutes)}`}
        </h2>
        <CardDescription>
          {hasQuestions
            ? `Use o material que preferir. Quando se sentir pronto, são ${formatQuestionCount(questions.length)}.`
            : 'Use o material que preferir. Hoje não há questões novas para esta sessão.'}
        </CardDescription>
      </CardHeader>
      <CardContent className="space-y-3">
        {hasQuestions ? (
          <Button onClick={onFinish}>Ir para as questões</Button>
        ) : (
          <Button
            disabled={setCompleted.isPending}
            onClick={() => setCompleted.mutate({ id, isCompleted: true }, { onSuccess: onFinish })}
          >
            Concluir sessão
          </Button>
        )}
        {setCompleted.isError && (
          <p role="alert" className="text-sm text-destructive">
            Não deu para salvar. Tente de novo em instantes.
          </p>
        )}
      </CardContent>
    </Card>
  )
}
