import type { StudySessionResponse } from '@repo/api-types'
import { useId } from 'react'
import { formatDayHeading } from '../utils/format'
import { StudySessionItem } from './study-session-item'

interface StudyDayProps {
  date: string
  today: string
  sessions: StudySessionResponse[]
}

export function StudyDay({ date, today, sessions }: StudyDayProps) {
  const headingId = useId()

  return (
    <section aria-labelledby={headingId}>
      <h2 id={headingId} className="font-semibold">
        {formatDayHeading(date, today)}
      </h2>
      <ul className="divide-y">
        {sessions.map((session) => (
          <StudySessionItem key={session.id} session={session} isUpcoming={date > today} />
        ))}
      </ul>
    </section>
  )
}
