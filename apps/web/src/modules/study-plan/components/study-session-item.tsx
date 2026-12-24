import { ServedNotices } from '@/modules/study-goal/components/served-notices'
import { SimilarTopics } from '@/modules/study-goal/components/similar-topics'
import { StudySessionAction } from '@/modules/study-session/components/study-session-action'
import type { StudySessionResponse } from '@repo/api-types'
import { cn } from '@repo/ui/lib/utils'
import { formatDuration, formatSessionSteps, formatTimeRange } from '../utils/format'
import { countSessionMinutes, describeSessionTitle } from '../utils/sessions'
import { SessionToggle } from './session-toggle'

interface StudySessionItemProps {
  session: StudySessionResponse
  isUpcoming: boolean
  isNext: boolean
}

export function StudySessionItem({ session, isUpcoming, isNext }: StudySessionItemProps) {
  const { id, kind, topicName, subjectName, practiceMode, isCompleted, examNoticeSlugs } = session
  const title = describeSessionTitle(session)
  const hasNothingLeft =
    kind === 'Study' && !practiceMode && session.outsideTopicCount < session.questionCount
  const details = [subjectName, kind === 'Study' && formatSessionSteps(session)].filter(Boolean)

  return (
    <li
      className={cn(
        'relative flex gap-3.5 rounded-xl px-3 py-4 transition-colors duration-300',
        !isUpcoming &&
          'before:absolute before:top-11 before:-bottom-3 before:left-6 before:w-0.5 before:-translate-x-1/2 last:before:hidden',
        isCompleted ? 'before:bg-primary' : 'before:bg-border',
        isNext && !isUpcoming && 'bg-light-soft',
      )}
    >
      {!isUpcoming && <SessionToggle id={id} title={title} isCompleted={isCompleted} />}
      <div className="flex min-w-0 flex-1 flex-col gap-3 sm:flex-row sm:items-center">
        <div className="min-w-0 flex-1 space-y-0.5">
          <p className={cn('font-medium', isCompleted && 'text-muted-foreground')}>{title}</p>
          {details.length > 0 && (
            <p className="text-sm text-muted-foreground">{details.join(' · ')}</p>
          )}
          {topicName && <ServedNotices slugs={examNoticeSlugs} />}
          {topicName && <SimilarTopics similarTopics={session.similarTopics} />}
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
          <div className={cn('flex justify-end', !isUpcoming && 'sm:w-24')}>
            {!isUpcoming && !isCompleted && (
              <StudySessionAction
                session={session}
                title={title}
                variant={isNext ? 'default' : 'outline'}
              />
            )}
          </div>
        </div>
      </div>
    </li>
  )
}
