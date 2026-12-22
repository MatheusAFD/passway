import { useSetSessionCompleted } from '@/services/http/study-plan/use-study-plan-service'
import type { StudySessionResponse } from '@repo/api-types'
import { Button, buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'
import { formatDuration, formatSessionSteps, formatTime } from '../utils/format'
import { toMinutes } from '../utils/routine'

interface StudySessionItemProps {
  session: StudySessionResponse
  isUpcoming: boolean
}

export function StudySessionItem({ session, isUpcoming }: StudySessionItemProps) {
  const setCompleted = useSetSessionCompleted()
  const { kind, topicName, topicSlug, practiceMode, isCompleted } = session
  const isReview = kind === 'Review'
  const reviewTitle = practiceMode ? 'Refazer o que errei' : 'Rever as anotações da semana'
  const title = isReview ? reviewTitle : topicName
  const minutes = toMinutes(session.endsAt) - toMinutes(session.startsAt)

  return (
    <li className="flex gap-4 py-4">
      <time className="w-12 shrink-0 tabular-nums text-muted-foreground">
        {formatTime(session.startsAt)}
      </time>
      <div className="min-w-0 flex-1 space-y-2">
        <div className="flex flex-wrap items-baseline justify-between gap-x-4">
          <p>
            <span className="font-medium">{title}</span>
            {session.subjectName && (
              <span className="text-muted-foreground"> · {session.subjectName}</span>
            )}
          </p>
          <span className="text-sm text-muted-foreground">{formatDuration(minutes)}</span>
        </div>

        {!isUpcoming && !isReview && (
          <p className="text-sm text-muted-foreground">{formatSessionSteps(session)}</p>
        )}
        {!isUpcoming && !isReview && !practiceMode && session.questionCount > 0 && (
          <p className="text-sm text-muted-foreground">
            Você já acertou todas as questões deste assunto.
          </p>
        )}

        {(!isUpcoming || isCompleted) && (
          <div className="flex flex-wrap items-center gap-2">
            {isCompleted && <span className="text-sm font-medium">✓ Concluída</span>}
            {!isCompleted && practiceMode && (
              <Link
                to="/practice/questions"
                search={{ topic: topicSlug ?? undefined, mode: practiceMode }}
                aria-label={`Praticar: ${title}`}
                className={buttonVariants({ variant: 'outline', size: 'sm' })}
              >
                Praticar
              </Link>
            )}
            <Button
              variant={isCompleted ? 'ghost' : 'default'}
              size="sm"
              aria-label={isCompleted ? `Desfazer: ${title}` : `Concluí: ${title}`}
              disabled={setCompleted.isPending}
              onClick={() => setCompleted.mutate({ id: session.id, isCompleted: !isCompleted })}
            >
              {isCompleted ? 'Desfazer' : 'Concluí'}
            </Button>
          </div>
        )}
        {setCompleted.isError && (
          <p role="alert" className="text-sm text-destructive">
            Não deu para salvar. Tente de novo em instantes.
          </p>
        )}
      </div>
    </li>
  )
}
