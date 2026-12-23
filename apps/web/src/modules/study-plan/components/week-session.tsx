import type { StudySessionResponse } from '@repo/api-types'
import { cn } from '@repo/ui/lib/utils'
import { Link } from '@tanstack/react-router'
import { formatDuration, formatTime } from '../utils/format'
import { countSessionMinutes, describeSessionTitle } from '../utils/sessions'
import { SessionToggle } from './session-toggle'

interface WeekSessionProps {
  session: StudySessionResponse
  isUpcoming: boolean
}

export function WeekSession({ session, isUpcoming }: WeekSessionProps) {
  const { id, topicSlug, subjectName, practiceMode, isCompleted } = session
  const title = describeSessionTitle(session)

  return (
    <li className="space-y-0.5 rounded-lg border bg-card p-2.5">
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
      {!isUpcoming && !isCompleted && practiceMode && (
        <Link
          to="/practice/questions"
          search={{ topic: topicSlug ?? undefined, mode: practiceMode }}
          aria-label={`Praticar: ${title}`}
          className="inline-flex min-h-8 items-center text-sm font-medium text-primary underline-offset-4 hover:underline pointer-coarse:min-h-11"
        >
          Praticar
        </Link>
      )}
    </li>
  )
}
