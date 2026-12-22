import { describe, expect, it } from 'vitest'
import { formatQuestionCount, formatScoreShare } from './format'

describe('formatScoreShare', () => {
  it.each([
    [11, 30, '36%'],
    [119, 120, '99%'],
    [-3, 30, '-10%'],
    [0, 0, '0%'],
  ])('shows %d of %d as %s', (points, maxPoints, expected) => {
    expect(formatScoreShare(points, maxPoints)).toBe(expected)
  })
})

describe('formatQuestionCount', () => {
  it('uses the singular for one', () => {
    expect(formatQuestionCount(1)).toBe('1 questão')
    expect(formatQuestionCount(30)).toBe('30 questões')
  })
})
