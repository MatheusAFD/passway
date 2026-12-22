import { describe, expect, it } from 'vitest'
import { countWeeklyMinutes, hasOverlap } from './routine'

const wednesday = { dayOfWeek: 'Wednesday', startsAt: '19:00:00', endsAt: '20:30:00' } as const
const saturday = { dayOfWeek: 'Saturday', startsAt: '14:00:00', endsAt: '16:00:00' } as const

function weekly(startsAt: string | null, endsAt: string | null) {
  return { dayOfWeek: 'Saturday', date: null, startsAt, endsAt } as const
}

describe('countWeeklyMinutes', () => {
  it('adds the availability', () => {
    expect(countWeeklyMinutes({ availability: [wednesday, saturday], restrictions: [] })).toBe(210)
  })

  it('discounts overlapping restrictions once', () => {
    const restrictions = [weekly('13:00:00', '15:00:00'), weekly('14:30:00', '15:30:00')]

    expect(countWeeklyMinutes({ availability: [wednesday, saturday], restrictions })).toBe(120)
  })

  it('discounts a whole day', () => {
    expect(
      countWeeklyMinutes({ availability: [saturday], restrictions: [weekly(null, null)] }),
    ).toBe(0)
  })

  it('ignores restrictions on a single date', () => {
    const restrictions = [{ dayOfWeek: null, date: '2026-12-26', startsAt: null, endsAt: null }]

    expect(countWeeklyMinutes({ availability: [saturday], restrictions })).toBe(120)
  })
})

describe('hasOverlap', () => {
  it.each([
    ['15:00:00', '17:00:00', true],
    ['16:00:00', '17:00:00', false],
    ['13:00:00', '14:00:00', false],
    ['13:00:00', '18:00:00', true],
  ])('compares %s to %s with the same day', (startsAt, endsAt, expected) => {
    expect(hasOverlap([wednesday, saturday, { dayOfWeek: 'Saturday', startsAt, endsAt }])).toBe(
      expected,
    )
  })

  it('accepts the same time on different days', () => {
    expect(hasOverlap([saturday, { ...saturday, dayOfWeek: 'Sunday' }])).toBe(false)
  })
})
