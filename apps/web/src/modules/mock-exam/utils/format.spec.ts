import { describe, expect, it } from 'vitest'
import {
  formatMinimum,
  formatPenalty,
  formatPoints,
  formatQuestionCount,
  formatScoreShare,
  formatStartDate,
  formatTimeLeft,
} from './format'

describe('formatTimeLeft', () => {
  it.each([
    [210 * 60, 'faltam 3h30'],
    [161 * 60 - 30, 'faltam 2h41'],
    [119 * 60, 'falta 1h59'],
    [60 * 60, 'falta 1h'],
    [59 * 60, 'faltam 59 min'],
    [10 * 60 + 1, 'faltam 11 min'],
    [10 * 60, 'faltam 10:00'],
    [65, 'falta 1:05'],
    [10, 'faltam 0:10'],
    [1, 'falta 0:01'],
    [0, 'faltam 0:00'],
  ])('shows %d seconds as %s', (seconds, expected) => {
    expect(formatTimeLeft(seconds)).toBe(expected)
  })
})

describe('formatPoints', () => {
  it.each([
    [62, '62 pontos'],
    [1, '1 ponto'],
    [0, '0 pontos'],
    [-1, '-1 ponto'],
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

describe('formatMinimum', () => {
  it.each([
    [{ points: 62, minimumPoints: 40, reachedMinimum: true }, 'Acima do mínimo do edital (40).'],
    [{ points: 11, minimumPoints: 40, reachedMinimum: false }, 'Abaixo do mínimo do edital (40).'],
    [
      { points: 62, minimumPoints: 40, reachedMinimum: false },
      'Abaixo do mínimo do edital em pelo menos uma parte da prova.',
    ],
    [{ points: 62, minimumPoints: null, reachedMinimum: true }, 'Acima do mínimo do edital.'],
  ])('explains %o as %s', (result, expected) => {
    expect(formatMinimum(result)).toBe(expected)
  })
})

describe('formatStartDate', () => {
  it('uses the day in São Paulo', () => {
    expect(formatStartDate('2026-12-23T01:30:00+00:00')).toBe('22/12/2026')
  })
})
