import { describe, expect, it } from 'vitest'
import {
  formatPenalty,
  formatPoints,
  formatQuestionCount,
  formatScoreShare,
  formatStartDate,
  formatTimeLeft,
} from './format'

describe('formatTimeLeft', () => {
  it.each([
    [210 * 60, '3h30'],
    [161 * 60 - 30, '2h41'],
    [59 * 60, '59 min'],
    [10 * 60 + 1, '11 min'],
    [10 * 60, '10:00'],
    [65, '1:05'],
    [0, '0:00'],
  ])('shows %d seconds as %s', (seconds, expected) => {
    expect(formatTimeLeft(seconds)).toBe(expected)
  })
})

describe('formatPoints', () => {
  it.each([
    [62, '62 pontos'],
    [1, '1 ponto'],
    [0, '0 pontos'],
    [-3, '-3 pontos'],
    [2.5, '2,5 pontos'],
  ])('formats %d as %s', (points, expected) => {
    expect(formatPoints(points)).toBe(expected)
  })
})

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

describe('formatPenalty', () => {
  it('explains the rule of the notice', () => {
    expect(formatPenalty(1)).toBe('errada desconta 1 ponto')
    expect(formatPenalty(0.5)).toBe('errada desconta 0,5 ponto')
    expect(formatPenalty(0)).toBe('errada não desconta')
  })
})

describe('formatStartDate', () => {
  it('uses the day in São Paulo', () => {
    expect(formatStartDate('2026-12-23T01:30:00+00:00')).toBe('22/12/2026')
  })
})
