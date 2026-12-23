import { formatQuestionCount } from '@/common/utils/format'
import { formatExamDate, formatExamShare } from '@/modules/exam-notices/utils/format'
import type {
  StudyForecastResponse,
  StudySessionResponse,
  TimeRestrictionResponse,
} from '@repo/api-types'
import { weekDays } from './week-days'

const MINUTES_PER_HOUR = 60
const HOURS_WORTH_ROUNDING = 10

const weekDayFormatter = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', timeZone: 'UTC' })
const fullDateFormatter = new Intl.DateTimeFormat('pt-BR', {
  weekday: 'long',
  day: 'numeric',
  month: 'long',
  timeZone: 'UTC',
})
const monthFormatter = new Intl.DateTimeFormat('pt-BR', { month: 'long', timeZone: 'UTC' })

export function formatDuration(minutes: number): string {
  const hours = Math.floor(minutes / MINUTES_PER_HOUR)
  const rest = minutes % MINUTES_PER_HOUR
  if (hours === 0) return `${rest} min`
  return rest === 0 ? `${hours}h` : `${hours}h${String(rest).padStart(2, '0')}`
}

export function formatTime(time: string): string {
  return time.slice(0, 5)
}

export function formatTimeRange(startsAt: string | null, endsAt: string | null): string {
  return startsAt && endsAt ? `${formatTime(startsAt)} às ${formatTime(endsAt)}` : 'o dia todo'
}

export function formatWeekRange(startsOn: string, endsOn: string): string {
  const [startMonth, endMonth] = [startsOn, endsOn].map((date) =>
    monthFormatter.format(new Date(date)),
  )
  const start = startMonth === endMonth ? getDay(startsOn) : `${getDay(startsOn)} de ${startMonth}`
  return `${start} a ${getDay(endsOn)} de ${endMonth}`
}

export function formatDayHeading(date: string, today: string): string {
  const weekDay = weekDayFormatter.format(new Date(date)).replace('-feira', '')
  if (date === today) return `Hoje, ${weekDay}`

  const [, month, day] = date.split('-')
  return `${weekDay.charAt(0).toUpperCase()}${weekDay.slice(1)}, ${day}/${month}`
}

export function formatFullDate(date: string): string {
  const text = fullDateFormatter.format(new Date(date))
  return `${text.charAt(0).toUpperCase()}${text.slice(1)}`
}

export function formatRestrictionDay({
  dayOfWeek,
  date,
}: Pick<TimeRestrictionResponse, 'dayOfWeek' | 'date'>): string {
  return dayOfWeek ? weekDays[dayOfWeek].every : formatExamDate(date)
}

export function formatMissedDay(missedOn: string, today: string): string {
  const yesterday = new Date(today)
  yesterday.setUTCDate(yesterday.getUTCDate() - 1)
  const subject =
    missedOn === yesterday.toISOString().slice(0, 10)
      ? 'Ontem não rolou'
      : 'Nem tudo rolou nos últimos dias'
  return `${subject}, tudo bem. Já reorganizei a semana.`
}

export function formatForecast(forecast: StudyForecastResponse, examDate: string): string {
  const { freeMinutes, coveredTopics, totalTopics, coveredShare } = forecast
  const until = `Até ${formatExamDate(examDate)}`
  if (coveredTopics === 0) {
    return `${until} não sobrou horário livre para nenhum dos ${totalTopics} assuntos.`
  }

  const time = `${until} você tem ${formatStudyTime(freeMinutes)}.`
  if (coveredTopics === totalTopics) return `${time} Cabem todos os ${totalTopics} assuntos.`

  const share = formatExamShare(coveredShare)
  return coveredTopics === 1
    ? `${time} Cabe 1 dos ${totalTopics} assuntos, que soma ${share} da prova.`
    : `${time} Cabem ${coveredTopics} dos ${totalTopics} assuntos, que somam ${share} da prova.`
}

export function formatSessionSteps({
  readingMinutes,
  questionCount,
}: Pick<StudySessionResponse, 'readingMinutes' | 'questionCount'>): string {
  const reading = `${readingMinutes} min de leitura`
  if (questionCount === 0) return reading
  return `${reading}, depois ${formatQuestionCount(questionCount)}`
}

function formatStudyTime(minutes: number): string {
  const hours = Math.floor(minutes / MINUTES_PER_HOUR)
  return hours < HOURS_WORTH_ROUNDING ? formatDuration(minutes) : `cerca de ${hours} horas`
}

function getDay(date: string): number {
  return Number(date.slice(-2))
}
