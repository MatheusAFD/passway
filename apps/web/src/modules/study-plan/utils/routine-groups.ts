import type { TimeRestrictionResponse } from '@repo/api-types'
import { formatRestrictionDay, formatTimeRange } from './format'
import { daysOfWeek, weekDays } from './week-days'

type RoutineTime = Omit<TimeRestrictionResponse, 'date'> & { date?: string | null }

interface RoutineGroup {
  day: string
  times: { index: number; label: string }[]
}

export function groupRoutineTimes(times: RoutineTime[], isWeekly: boolean): RoutineGroup[] {
  const groups = new Map<string, RoutineGroup['times']>()
  const ordered = times
    .map((time, index) => ({ ...time, index }))
    .sort((one, other) => getOrder(one).localeCompare(getOrder(other)))
  for (const { index, dayOfWeek, date = null, startsAt, endsAt } of ordered) {
    const day =
      isWeekly && dayOfWeek ? weekDays[dayOfWeek].name : formatRestrictionDay({ dayOfWeek, date })
    const label = formatTimeRange(startsAt, endsAt)
    groups.set(day, [...(groups.get(day) ?? []), { index, label }])
  }
  return [...groups].map(([day, dayTimes]) => ({ day, times: dayTimes }))
}

function getOrder({ dayOfWeek, date, startsAt }: RoutineTime): string {
  const day = dayOfWeek ? `0${daysOfWeek.indexOf(dayOfWeek)}` : date
  return `${day} ${startsAt ?? ''}`
}
