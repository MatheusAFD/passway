import { StudySessionAction } from '@/modules/study-session/components/study-session-action'
import type { StudySessionResponse } from '@repo/api-types'
import { cn } from '@repo/ui/lib/utils'
import { formatDuration, formatTime } from '../utils/format'
import { countSessionMinutes, describeSessionTitle } from '../utils/sessions'
import { SessionToggle } from './session-toggle'

interface WeekSessionProps {
  session: StudySessionResponse
  isUpcoming: boolean
}

export function WeekSession({ session, isUpcoming }: WeekSessionProps) {
  const { id, topicName, subjectName, isCompleted, examNoticeSlugs } = session
  const title = describeSessionTitle(session)

  return (
    <li
      className={cn(
        'space-y-0.5 rounded-xl border bg-card p-2.5 transition-colors duration-300',
        isCompleted && 'border-transparent bg-primary-soft/60',
      )}
    >
      <div className="flex items-start justify-between gap-1">
        <p className="text-xs whitespace-nowrap text-muted-foreground tabular-nums">
          {`${formatTime(session.startsAt)} · ${formatDuration(countSessionMinutes(session))}`}
        </p>
        {!isUpcoming && <SessionToggle id={id} title={title} isCompleted={isCompleted} />}
      </div>
      <p
        className={cn(
          'text-sm leading-snug font-medium break-words hyphens-auto [hyphenate-limit-chars:16_6_4]',
          isCompleted && 'text-muted-foreground',
        )}
      >
        {title}
      </p>
      {subjectName && <p className="text-xs text-muted-foreground">{subjectName}</p>}
      {topicName && examNoticeSlugs.length > 1 && (
        <p className="text-xs text-muted-foreground">
          {`Serve para ${examNoticeSlugs.length} provas`}
        </p>
      )}
      {!isUpcoming && !isCompleted && (
        <StudySessionAction session={session} title={title} variant="link" className="h-8 px-0" />
      )}
    </li>
  )
}
