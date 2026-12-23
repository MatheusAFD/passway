import { afterEach, describe, expect, it, vi } from 'vitest'
import { formatDaysLeft, formatExamDate, formatExamShare } from './format'

describe('formatExamDate', () => {
  afterEach(() => vi.unstubAllEnvs())

  it('keeps the day in time zones behind utc', () => {
    vi.stubEnv('TZ', 'America/Sao_Paulo')

    expect(formatExamDate('2027-06-14')).toBe('14/06/2027')
  })

  it('explains a missing date', () => {
    expect(formatExamDate(null)).toBe('data a definir')
  })
})

describe('formatDaysLeft', () => {
  it.each([
    [null, 'Data a definir'],
    ['2026-12-22', 'Já passou'],
    ['2026-12-23', 'É hoje'],
    ['2026-12-24', 'Falta 1 dia'],
    ['2027-06-14', 'Faltam 173 dias'],
  ])('describes %s', (date, expected) => {
    expect(formatDaysLeft(date, '2026-12-23')).toBe(expected)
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
