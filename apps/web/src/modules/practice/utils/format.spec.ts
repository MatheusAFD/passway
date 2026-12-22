import { describe, expect, it } from 'vitest'
import { formatAccuracy, formatChoice } from './format'

describe('formatAccuracy', () => {
  it.each([
    [{ answered: 0, correct: 0 }, 'ainda sem respostas'],
    [{ answered: 1, correct: 0 }, '0 de 1 certa · 0%'],
    [{ answered: 10, correct: 7 }, '7 de 10 certas · 70%'],
    [{ answered: 3, correct: 1 }, '1 de 3 certas · 33%'],
  ])('formats %o as %s', (progress, expected) => {
    expect(formatAccuracy(progress).replace(/\u00a0/g, ' ')).toBe(expected)
  })

  it('does not round almost everything up to 100%', () => {
    expect(formatAccuracy({ answered: 300, correct: 299 })).toBe('299 de 300 certas · 99%')
  })
})

describe('formatChoice', () => {
  it.each([
    ['TrueFalse', 'C', 'Certo'],
    ['TrueFalse', 'E', 'Errado'],
    ['MultipleChoice', 'E', 'letra E'],
  ] as const)('formats %s %s as %s', (type, choice, expected) => {
    expect(formatChoice(type, choice)).toBe(expected)
  })
})
