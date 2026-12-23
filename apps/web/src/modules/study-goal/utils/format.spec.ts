import { describe, expect, it } from 'vitest'
import { formatImpact } from './format'

describe('formatImpact', () => {
  it.each([
    [{ newTopics: 12, sharedTopics: 5 }, '12 assuntos novos, 5 já estão no seu plano'],
    [{ newTopics: 1, sharedTopics: 1 }, '1 assunto novo, 1 já está no seu plano'],
    [{ newTopics: 3, sharedTopics: 0 }, '3 assuntos novos'],
  ])('describes %o', (impact, expected) => {
    expect(formatImpact(impact)).toBe(expected)
  })
})
