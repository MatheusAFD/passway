import type {
  AvailableTimeResponse,
  StudyRoutineResponse,
  TimeRestrictionResponse,
} from '@repo/api-types'

const MINUTES_PER_DAY = 24 * 60

export function toMinutes(time: string): number {
  const [hours, minutes] = time.split(':').map(Number)
  return hours * 60 + minutes
}

export function countWeeklyMinutes({ availability, restrictions }: StudyRoutineResponse): number {
  return availability.reduce((total, time) => {
    const sameDay = restrictions.filter((restriction) => restriction.dayOfWeek === time.dayOfWeek)
    let minutes = 0
    for (let minute = toMinutes(time.startsAt); minute < toMinutes(time.endsAt); minute++) {
      if (!sameDay.some((restriction) => covers(restriction, minute))) minutes++
    }
    return total + minutes
  }, 0)
}

export function hasOverlap(availability: AvailableTimeResponse[]): boolean {
  return availability.some((time, index) =>
    availability
      .slice(index + 1)
      .some(
        (other) =>
          other.dayOfWeek === time.dayOfWeek &&
          other.startsAt < time.endsAt &&
          time.startsAt < other.endsAt,
      ),
  )
}

export function getTodayInSaoPaulo(): string {
  // The Swedish locale writes dates as yyyy-mm-dd, the format used by the API and by date inputs.
  return new Intl.DateTimeFormat('sv-SE', { timeZone: 'America/Sao_Paulo' }).format(new Date())
}

function covers({ startsAt, endsAt }: TimeRestrictionResponse, minute: number): boolean {
  const start = startsAt ? toMinutes(startsAt) : 0
  const end = endsAt ? toMinutes(endsAt) : MINUTES_PER_DAY
  return minute >= start && minute < end
}
