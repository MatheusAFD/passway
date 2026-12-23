import type { StudySessionResponse } from '@repo/api-types'
import { describe, expect, it } from 'vitest'
import { countSessionMinutes, describeSessionTitle, groupByWeekDay } from './sessions'

const session: StudySessionResponse = {
  id: 'session',
  date: '2026-12-23',
  startsAt: '19:30:00',
  endsAt: '20:10:00',
  kind: 'Study',
  topicSlug: 'crase',
  topicName: 'Crase',
  subjectName: 'Língua Portuguesa',
  readingMinutes: 15,
  questionCount: 6,
  outsideTopicCount: 0,
  practiceMode: 'New',
  isCompleted: false,
  examNoticeSlugs: ['exemplo'],
  isStarted: false,
  isExtra: false,
}

describe('groupByWeekDay', () => {
  it('keeps the days without sessions', () => {
    const days = groupByWeekDay([session], { startsOn: '2026-12-21', endsOn: '2026-12-27' })

    expect(days).toHaveLength(7)
    expect(days.map(({ sessions }) => sessions.length)).toEqual([0, 0, 1, 0, 0, 0, 0])
    expect(days.at(-1)?.date).toBe('2026-12-27')
  })
})

describe('describeSessionTitle', () => {
  it.each([
    [session, 'Crase'],
    [{ ...session, kind: 'Review', practiceMode: 'Wrong' }, 'Refazer o que errei'],
    [{ ...session, kind: 'Review', practiceMode: null }, 'Rever as anotações da semana'],
  ] as const)('names the session', (value, title) => {
    expect(describeSessionTitle(value)).toBe(title)
  })
})

describe('countSessionMinutes', () => {
  it('counts from start to end', () => {
    expect(countSessionMinutes(session)).toBe(40)
  })
})
