import type { StudySessionResponse } from '@repo/api-types'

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
