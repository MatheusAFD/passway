import { afterEach, describe, expect, it, vi } from 'vitest'
import { formatExamDate, formatExamShare } from './format'

describe('formatExamDate', () => {
  afterEach(() => vi.unstubAllEnvs())

  it('keeps the day in time zones behind utc', () => {
    vi.stubEnv('TZ', 'America/Sao_Paulo')

    expect(formatExamDate('2027-06-14')).toBe('14/06/2027')
  })

  it('explains a missing date', () => {
    expect(formatExamDate(null)).toBe('Data a definir')
  })
})

describe('formatExamShare', () => {
  it.each([
    [0.255, '25,5%'],
    [0.25, '25%'],
    [1 / 3, '33,3%'],
  ])('formats %d as %s', (share, expected) => {
    expect(formatExamShare(share)).toBe(expected)
  })
})
