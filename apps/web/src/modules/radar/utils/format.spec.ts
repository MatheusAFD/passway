import { describe, expect, it } from 'vitest'
import {
  describeMove,
  formatDeadline,
  formatLastDays,
  formatOffer,
  formatPlace,
  formatUpdate,
  getSourceHost,
} from './format'

describe('formatUpdate', () => {
  it.each([
    ['2026-12-23T21:40:00Z', 'Atualizado hoje às 18:40'],
    ['2026-12-22T21:40:00Z', 'Atualizado ontem às 18:40'],
    ['2026-12-10T21:40:00Z', 'Atualizado em 10/12/2026 às 18:40'],
  ])('describes %s', (searchedAt, expected) => {
    expect(formatUpdate(searchedAt, new Date('2026-12-23T22:00:00Z'))).toBe(expected)
  })
})

describe('formatPlace', () => {
  it('adds the state', () => {
    expect(formatPlace({ organization: 'Tribunal', region: 'SP' })).toBe('Tribunal · São Paulo')
  })

  it('leaves out the whole country', () => {
    expect(formatPlace({ organization: 'Tribunal', region: 'BR' })).toBe('Tribunal')
  })
})

describe('formatDeadline', () => {
  it.each([
    ['2027-01-15', false, 'Inscrições até 15/01/2027'],
    [null, false, 'Prazo não informado'],
    ['2026-12-10', true, 'Inscrições encerradas'],
  ])('describes %s', (registrationEndsOn, isRegistrationOver, expected) => {
    expect(formatDeadline({ registrationEndsOn, isRegistrationOver })).toBe(expected)
  })
})

describe('formatLastDays', () => {
  it.each([
    [null, null],
    ['2026-12-22', null],
    ['2026-12-23', 'Último dia'],
    ['2026-12-24', 'Falta 1 dia'],
    ['2026-12-28', 'Faltam 5 dias'],
    ['2026-12-30', 'Faltam 7 dias'],
    ['2026-12-31', null],
  ])('describes %s', (registrationEndsOn, expected) => {
    expect(formatLastDays(registrationEndsOn, '2026-12-23')).toBe(expected)
  })
})

describe('formatOffer', () => {
  it.each([
    [{ vacancies: 1200, salary: 'R$ 5.200', board: 'Banca' }, '1.200 vagas · R$ 5.200 · Banca'],
    [{ vacancies: 1, salary: null, board: 'Banca' }, '1 vaga · Banca'],
    [{ vacancies: null, salary: null, board: null }, ''],
  ])('describes %j', (offer, expected) => {
    expect(formatOffer(offer)).toBe(expected)
  })
})

describe('getSourceHost', () => {
  it.each([
    ['https://www.example.com/edital?id=1', 'example.com'],
    ['https://concurso.exemplo.jus.br/edital', 'concurso.exemplo.jus.br'],
  ])('reads %s', (sourceUrl, expected) => {
    expect(getSourceHost(sourceUrl)).toBe(expected)
  })
})

describe('describeMove', () => {
  it.each([
    [null, 'Interested', 'Exemplo entrou nos seus interesses.'],
    [null, 'Dismissed', 'Exemplo foi para os dispensados.'],
    ['Interested', null, 'Exemplo saiu dos seus interesses.'],
    ['Dismissed', null, 'Exemplo voltou para os resultados.'],
  ] as const)('describes going from %s to %s', (previous, decision, expected) => {
    expect(describeMove({ name: 'Exemplo', decision: previous }, decision)).toBe(expected)
  })
})
