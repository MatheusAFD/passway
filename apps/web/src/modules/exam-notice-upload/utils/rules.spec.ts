import { describe, expect, it } from 'vitest'
import { review } from './fixtures'
import { buildRules, getMissingRules, parseDecimal, toRulesForm } from './rules'

const form = toRulesForm(review.rules)

describe('parseDecimal', () => {
  it.each([
    ['0,25', 0.25],
    ['0.5', 0.5],
    [' 12 ', 12],
    ['0', 0],
    ['', null],
  ])('reads %j', (value, expected) => {
    expect(parseDecimal(value)).toBe(expected)
  })

  it.each(['abc', '1,2,3', '-1', ','])('refuses %j', (value) => {
    expect(parseDecimal(value)).toBeNaN()
  })
})

describe('toRulesForm', () => {
  it('splits the duration and leaves what was not found empty', () => {
    expect(form).toMatchObject({
      officialHours: '4',
      officialMinutes: '0',
      objective: null,
      examDate: '',
      minimumScore: '',
    })
  })
})

describe('buildRules', () => {
  it('uses the official duration until another one is typed', () => {
    expect(buildRules(form)).toEqual({
      name: 'ORG 2026: Analista',
      organization: 'Órgão de Exemplo',
      board: 'Banca',
      year: 2026,
      examDate: null,
      durationMinutes: 240,
      officialDurationMinutes: 240,
      wrongAnswerPenalty: 1,
      minimumScore: null,
    })
  })

  it('keeps both durations apart', () => {
    const rules = buildRules({
      ...form,
      objective: { hours: '3', minutes: '30' },
      minimumScore: '10,5',
      examDate: '2027-03-07',
    })

    expect(rules).toMatchObject({
      durationMinutes: 210,
      officialDurationMinutes: 240,
      minimumScore: 10.5,
      examDate: '2027-03-07',
    })
  })

  it('accepts a notice without an official duration', () => {
    const rules = buildRules({
      ...form,
      officialHours: '',
      officialMinutes: '',
      objective: { hours: '3', minutes: '' },
    })

    expect(rules).toMatchObject({ durationMinutes: 180, officialDurationMinutes: null })
  })
})

describe('getMissingRules', () => {
  it('finds nothing missing in a complete form', () => {
    expect(getMissingRules(form)).toEqual([])
  })

  it.each([
    [{ name: ' ' }, 'o nome da prova'],
    [{ organization: 'a' }, 'o órgão'],
    [{ board: '' }, 'a banca'],
    [{ year: '26' }, 'o ano'],
    [{ officialHours: '', officialMinutes: '' }, 'a duração da prova'],
    [{ officialHours: '30' }, 'a duração da prova'],
    [{ objective: { hours: '0', minutes: '0' } }, 'o tempo da parte objetiva'],
    [{ wrongAnswerPenalty: '' }, 'o desconto por resposta errada'],
    [{ minimumScore: 'dez' }, 'uma nota mínima válida'],
  ])('names what %o leaves out', (change, expected) => {
    expect(getMissingRules({ ...form, ...change })).toEqual([expected])
    expect(buildRules({ ...form, ...change })).toBeNull()
  })
})
