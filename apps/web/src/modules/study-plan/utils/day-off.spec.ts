import type { DayOffPreviewResponse, DayOffSessionResponse } from '@repo/api-types'
import { describe, expect, it } from 'vitest'
import { describeDayOff } from './day-off'

const thursday = '2026-12-24'
const friday = '2026-12-25'

function createSession(
  date: string,
  topicSlug: string,
  isCompleted = false,
): DayOffSessionResponse {
  return {
    date,
    startsAt: '20:00:00',
    endsAt: '20:50:00',
    kind: 'Study',
    topicSlug,
    topicName: `Assunto ${topicSlug}`,
    subjectName: 'Matéria',
    isStarted: isCompleted,
    isCompleted,
    isExtra: false,
  }
}

function createPreview(preview: Partial<DayOffPreviewResponse>): DayOffPreviewResponse {
  return { date: thursday, now: [], after: [], droppedTopics: [], ...preview }
}

describe('describeDayOff', () => {
  it('says to which day each topic of the day goes', () => {
    const preview = createPreview({
      now: [createSession(thursday, 'crase'), createSession(friday, 'atos')],
      after: [createSession(friday, 'crase')],
    })

    expect(describeDayOff(preview, thursday)).toEqual({
      moved: [{ slug: 'crase', name: 'Assunto crase', date: friday }],
      dropped: [],
    })
  })

  it('never points to a missed session of an earlier day', () => {
    const preview = createPreview({
      now: [createSession('2026-12-22', 'crase'), createSession(thursday, 'crase')],
      after: [createSession('2026-12-22', 'crase'), createSession(friday, 'crase')],
    })

    expect(describeDayOff(preview, thursday).moved[0]?.date).toBe(friday)
  })

  it('lists what no longer fits, also from other days', () => {
    const preview = createPreview({
      now: [createSession(thursday, 'crase'), createSession(friday, 'atos')],
      after: [createSession(friday, 'crase')],
      droppedTopics: [{ slug: 'atos', name: 'Assunto atos', subjectName: 'Matéria' }],
    })

    expect(describeDayOff(preview, thursday).dropped).toEqual(['Assunto atos'])
  })

  it('names a topic with two sessions once and leaves out what is already done', () => {
    const preview = createPreview({
      now: [
        createSession(thursday, 'crase'),
        createSession(thursday, 'crase'),
        createSession(thursday, 'atos', true),
      ],
      after: [createSession(friday, 'crase'), createSession(friday, 'atos')],
    })

    expect(describeDayOff(preview, thursday).moved.map(({ slug }) => slug)).toEqual(['crase'])
  })
})
