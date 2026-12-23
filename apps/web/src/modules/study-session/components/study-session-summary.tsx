import { useSetSessionCompleted } from '@/modules/study-plan/hooks/use-set-session-completed'
import type { StudySessionDetailsResponse } from '@repo/api-types'
import { Arches } from '@repo/ui/components/arches'
import { Button, buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import { cn } from '@repo/ui/lib/utils'
import { Link } from '@tanstack/react-router'
import { useEffect, useRef } from 'react'
import { describeResult, summarizeAnswers } from '../utils/progress'

interface StudySessionSummaryProps {
  session: StudySessionDetailsResponse
  onAnswerRest: () => void
}

export function StudySessionSummary({ session, onAnswerRest }: StudySessionSummaryProps) {
  const headingRef = useRef<HTMLHeadingElement>(null)
  const setCompleted = useSetSessionCompleted()
  const { id, isCompleted } = session
  const summary = summarizeAnswers(session)

  useEffect(() => {
    headingRef.current?.focus()
  }, [])

  return (
    <Card
      className={cn('relative overflow-clip', isCompleted && 'surface-deep border-transparent')}
    >
      {isCompleted && (
        <Arches
          isLit
          className="absolute -bottom-px right-4 w-56 text-primary opacity-90 max-sm:-right-16 max-sm:opacity-30"
        />
      )}
      <CardHeader className="relative sm:p-8 sm:pb-6">
        <h2
          ref={headingRef}
          tabIndex={-1}
          className="text-2xl font-semibold tracking-tight outline-none"
        >
          {isCompleted ? 'Sessão concluída' : 'Você chegou ao fim'}
        </h2>
        <p className="text-muted-foreground">{describeResult(summary)}</p>
      </CardHeader>
      <CardContent className="relative space-y-3 sm:px-8 sm:pb-8">
        <div className="flex flex-wrap gap-2">
          {isCompleted ? (
            <Link to="/dashboard" className={buttonVariants()}>
              Voltar para hoje
            </Link>
          ) : (
            <Button
              disabled={setCompleted.isPending}
              onClick={() => setCompleted.mutate({ id, isCompleted: true })}
            >
              Concluir sessão
            </Button>
          )}
          {summary.correct < summary.answered && (
            <Link
              to="/practice/questions"
              search={{ mode: 'Wrong' }}
              className={buttonVariants({ variant: 'outline' })}
            >
              Refazer o que errei
            </Link>
          )}
          {summary.answered < summary.total && (
            <Button variant="outline" onClick={onAnswerRest}>
              Responder o que faltou
            </Button>
          )}
        </div>
        {setCompleted.isError && (
          <p role="alert" className="text-sm text-destructive">
            Não deu para salvar. Tente de novo em instantes.
          </p>
        )}
      </CardContent>
    </Card>
  )
}
