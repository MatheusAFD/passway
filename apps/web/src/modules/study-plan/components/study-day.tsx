import { useFocusAfterChange } from '@/common/hooks/use-focus-after-change'
import type { StudySessionResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { cn } from '@repo/ui/lib/utils'
import { formatDayHeading } from '../utils/format'
import { CancelDayOff } from './cancel-day-off'
import { DayOffDialog } from './day-off-dialog'
import { WeekSession } from './week-session'

interface StudyDayProps {
  date: string
  today: string
  isDayOff: boolean
  sessions: StudySessionResponse[]
}

export function StudyDay({ date, today, isDayOff, sessions }: StudyDayProps) {
  const headingRef = useFocusAfterChange<HTMLHeadingElement>(isDayOff)
  const isToday = date === today
  const heading = formatDayHeading(date, today)
  const [weekDay, day] = heading.split(', ')
  const isEmpty = sessions.length === 0
  const canTakeDayOff =
    !isDayOff && date >= today && sessions.some(({ isCompleted }) => !isCompleted)

  return (
    <section
      aria-label={heading}
      className={cn(
        'min-w-0 lg:p-2',
        isToday && 'lg:bg-light-soft',
        isEmpty && !isDayOff && 'max-lg:hidden',
      )}
    >
      <div className="flex items-center justify-between pb-2 lg:items-start lg:pl-1">
        <h2
          ref={headingRef}
          tabIndex={-1}
          className="flex items-baseline gap-2 text-sm font-semibold outline-none lg:flex-col lg:gap-0"
        >
          <span className="flex items-center gap-1.5">
            {isToday && (
              <span
                aria-hidden="true"
                className="h-3 w-2.5 rounded-t-full rounded-b-[1px] bg-light"
              />
            )}
            {weekDay}
          </span>
          <span className="text-xs font-normal text-muted-foreground">{day}</span>
        </h2>
        {canTakeDayOff && (
          <DayOffDialog date={date} today={today}>
            <Button
              variant="ghost"
              size="sm"
              aria-label={`Tirar folga: ${heading}`}
              className="h-7 px-2 text-xs text-muted-foreground"
            >
              Folga
            </Button>
          </DayOffDialog>
        )}
      </div>
      {isDayOff && (
        <div className="pb-2 lg:px-1">
          <p className="text-xs text-muted-foreground">Folga. Descanse.</p>
          {date >= today && (
            <CancelDayOff date={date} today={today} variant="link" className="h-8 px-0 text-xs" />
          )}
        </div>
      )}
      {isEmpty && !isDayOff && <p className="px-1 text-xs text-muted-foreground">Livre</p>}
      {!isEmpty && (
        <ul className="space-y-2">
          {sessions.map((session) => (
            <WeekSession key={session.id} session={session} isUpcoming={date > today} />
          ))}
        </ul>
      )}
    </section>
  )
}
