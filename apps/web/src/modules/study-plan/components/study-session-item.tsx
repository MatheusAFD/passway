import type { StudySessionResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { cn } from '@repo/ui/lib/utils'
import { Link } from '@tanstack/react-router'
import { formatDuration, formatSessionSteps, formatTimeRange } from '../utils/format'
import { countSessionMinutes, describeSessionTitle } from '../utils/sessions'
import { SessionToggle } from './session-toggle'

interface StudySessionItemProps {
  session: StudySessionResponse
  isUpcoming: boolean
  isNext: boolean
}

export function StudySessionItem({ session, isUpcoming, isNext }: StudySessionItemProps) {
  const { id, kind, topicSlug, subjectName, practiceMode, isCompleted } = session
  const title = describeSessionTitle(session)
  const hasNothingLeft =
    kind === 'Study' && !practiceMode && session.outsideTopicCount < session.questionCount
  const details = [subjectName, kind === 'Study' && formatSessionSteps(session)].filter(Boolean)

  return (
    <li className="flex gap-3.5 py-4">
      {!isUpcoming && <SessionToggle id={id} title={title} isCompleted={isCompleted} />}
      <div className="flex min-w-0 flex-1 flex-col gap-3 sm:flex-row sm:items-center">
        <div className="min-w-0 flex-1 space-y-0.5">
          <p className={cn('font-medium', isCompleted && 'text-muted-foreground')}>{title}</p>
          {details.length > 0 && (
            <p className="text-sm text-muted-foreground">{details.join(' · ')}</p>
          )}
          {!isUpcoming && hasNothingLeft && (
            <p className="text-sm text-muted-foreground">
              Você já acertou todas as questões deste assunto.
            </p>
          )}
        </div>
        <div className="flex items-center justify-between gap-4">
          <p className="text-sm text-muted-foreground tabular-nums sm:text-right">
            <span className="sm:block">{formatTimeRange(session.startsAt, session.endsAt)}</span>
            <span className="max-sm:before:content-['_·_']">
              {formatDuration(countSessionMinutes(session))}
            </span>
          </p>
          <div className={cn('flex justify-end', !isUpcoming && 'sm:w-20')}>
            {!isUpcoming && !isCompleted && practiceMode && (
              <Link
                to="/practice/questions"
                search={{ topic: topicSlug ?? undefined, mode: practiceMode }}
                aria-label={`Praticar: ${title}`}
                className={buttonVariants({ variant: isNext ? 'default' : 'outline', size: 'sm' })}
              >
                Praticar
              </Link>
            )}
          </div>
        </div>
      </div>
    </li>
  )
}
