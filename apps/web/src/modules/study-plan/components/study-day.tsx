import type { StudySessionResponse } from '@repo/api-types'
import { cn } from '@repo/ui/lib/utils'
import { formatDayHeading } from '../utils/format'
import { WeekSession } from './week-session'

interface StudyDayProps {
  date: string
  today: string
  isDayOff: boolean
  sessions: StudySessionResponse[]
}

export function StudyDay({ date, today, isDayOff, sessions }: StudyDayProps) {
  const isToday = date === today
  const heading = formatDayHeading(date, today)
  const [weekDay, day] = heading.split(', ')
  const isEmpty = sessions.length === 0

  return (
    <section
      aria-label={heading}
      className={cn(
        'min-w-0 lg:p-2',
        isToday && 'lg:bg-primary-soft/50',
        isEmpty && 'max-lg:hidden',
      )}
    >
      <h2 className="flex items-baseline gap-2 pb-2.5 text-sm font-semibold lg:flex-col lg:gap-0 lg:px-1">
        <span className={cn(isToday && 'text-primary')}>{weekDay}</span>
        <span className="text-xs font-normal text-muted-foreground">{day}</span>
      </h2>
      {isEmpty ? (
        <p className="px-1 text-xs text-muted-foreground">{isDayOff ? 'Folga' : 'Livre'}</p>
      ) : (
        <ul className="space-y-2">
          {sessions.map((session) => (
            <WeekSession key={session.id} session={session} isUpcoming={date > today} />
          ))}
        </ul>
      )}
    </section>
  )
}
