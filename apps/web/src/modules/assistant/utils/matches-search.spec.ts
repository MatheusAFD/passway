import { describe, expect, it } from 'vitest'
import { matchesSearch } from './matches-search'

describe('matchesSearch', () => {
  it.each([
    ['Licitações e contratos', 'licitacoes', true],
    ['Licitações e contratos', 'CONTRATOS licit', true],
    ['Emprego da crase', 'emprego público', false],
  ])('looks in "%s" for "%s"', (text, query, expected) => {
    expect(matchesSearch(text, query)).toBe(expected)
  })
})
