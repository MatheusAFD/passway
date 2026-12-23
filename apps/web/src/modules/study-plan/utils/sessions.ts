import type { StudySessionResponse } from '@repo/api-types'
import { toMinutes } from './routine'

const minutesPerDay = 24 * 60

interface StudyDay {
  date: string
  sessions: StudySessionResponse[]
}

export function groupByDay(sessions: StudySessionResponse[]): StudyDay[] {
  const days = new Map<string, StudySessionResponse[]>()
  for (const session of sessions) {
    days.set(session.date, [...(days.get(session.date) ?? []), session])
  }
  return [...days].map(([date, daySessions]) => ({ date, sessions: daySessions }))
}

export function groupByWeekDay(
  sessions: StudySessionResponse[],
  { startsOn, endsOn }: { startsOn: string; endsOn: string },
): StudyDay[] {
  const days: StudyDay[] = []
  const date = new Date(startsOn)
  while (date <= new Date(endsOn)) {
    const day = date.toISOString().slice(0, 10)
    days.push({ date: day, sessions: sessions.filter((session) => session.date === day) })
    date.setUTCDate(date.getUTCDate() + 1)
  }
  return days
}

export function describeSessionTitle({
  kind,
  topicName,
  practiceMode,
}: Pick<StudySessionResponse, 'kind' | 'topicName' | 'practiceMode'>): string {
  if (kind === 'Study' && topicName) return topicName
  return practiceMode ? 'Refazer o que errei' : 'Rever as anotações da semana'
}

export function countSessionsDone(
  sessions: Pick<StudySessionResponse, 'isExtra' | 'isCompleted'>[],
): { done: number; total: number } {
  const done = sessions.filter(({ isCompleted }) => isCompleted).length
  const pending = sessions.filter(({ isExtra, isCompleted }) => !isExtra && !isCompleted).length
  return { done, total: done + pending }
}

export function countSessionMinutes({
  startsAt,
  endsAt,
}: Pick<StudySessionResponse, 'startsAt' | 'endsAt'>): number {
  const minutes = toMinutes(endsAt) - toMinutes(startsAt)
  return minutes < 0 ? minutes + minutesPerDay : minutes
}
