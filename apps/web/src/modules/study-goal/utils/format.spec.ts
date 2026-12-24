import { describe, expect, it } from 'vitest'
import { formatImpact, formatServedNotices, formatSharedTopics, formatSimilarTopic } from './format'

describe('formatImpact', () => {
  it.each([
    [{ newTopics: 12, sharedTopics: 5 }, '12 assuntos novos, 5 já estão no seu plano'],
    [{ newTopics: 1, sharedTopics: 1 }, '1 assunto novo, 1 já está no seu plano'],
    [{ newTopics: 3, sharedTopics: 0 }, '3 assuntos novos'],
  ])('describes %o', (impact, expected) => {
    expect(formatImpact(impact)).toBe(expected)
  })
})

describe('formatServedNotices', () => {
  const stm = { examNoticeSlug: 'stm', examNoticeName: 'STM 2025: Técnico' }
  const trt = { examNoticeSlug: 'trt', examNoticeName: 'TRT 10 2024: Técnico' }
  const anatel = { examNoticeSlug: 'anatel', examNoticeName: 'ANATEL 2024: Especialista' }

  it.each([
    [['stm'], 'Serve para STM 2025'],
    [['stm', 'trt'], 'Serve para STM 2025 e TRT 10 2024'],
    [['stm', 'trt', 'anatel'], 'Serve para STM 2025, TRT 10 2024 e ANATEL 2024'],
  ])('names the notices of %o', (slugs, expected) => {
    expect(formatServedNotices(slugs, [stm, trt, anatel])).toBe(expected)
  })

  it('keeps the whole name when two notices start the same way', () => {
    const analyst = { examNoticeSlug: 'analyst', examNoticeName: 'STM 2025: Analista' }

    expect(formatServedNotices(['stm', 'trt'], [stm, analyst, trt])).toBe(
      'Serve para STM 2025: Técnico e TRT 10 2024',
    )
  })

  it('says nothing to who studies for one notice', () => {
    expect(formatServedNotices(['stm'], [stm])).toBeNull()
  })

  it('says nothing about a notice the person does not study', () => {
    expect(formatServedNotices(['other'], [stm, trt])).toBeNull()
  })
})

describe('formatSharedTopics', () => {
  const crase = { slug: 'crase', otherExamNoticeSlugs: ['trt'] }
  const syntax = { slug: 'syntax', otherExamNoticeSlugs: [] }

  it.each([
    [[{ topics: [crase, syntax] }], '1 de 2 assuntos serve para outra prova sua'],
    [
      [{ topics: [crase] }, { topics: [crase, { ...syntax, otherExamNoticeSlugs: ['trt'] }] }],
      '2 de 2 assuntos servem para outra prova sua',
    ],
    [[{ topics: [syntax] }], null],
  ])('counts each topic of %o once', (subjects, expected) => {
    expect(formatSharedTopics({ subjects })).toBe(expected)
  })
})

describe('formatSimilarTopic', () => {
  const stm = { examNoticeSlug: 'stm', examNoticeName: 'STM 2025: Técnico' }
  const anatel = { examNoticeSlug: 'anatel', examNoticeName: 'ANATEL 2024: Especialista' }
  const similar = { topicName: 'Controle', difference: null, examNoticeSlugs: ['anatel'] }

  it('says what changes there', () => {
    expect(
      formatSimilarTopic({ ...similar, difference: 'lá cai também controle' }, [stm, anatel]),
    ).toBe('Parecido em ANATEL 2024: lá cai também controle')
  })

  it('names the topic when nothing says what changes', () => {
    expect(
      formatSimilarTopic({ ...similar, examNoticeSlugs: ['stm', 'anatel'] }, [stm, anatel]),
    ).toBe('Parecido com Controle, que serve para STM 2025 e ANATEL 2024')
  })

  it('says nothing about a notice the person does not study', () => {
    expect(formatSimilarTopic(similar, [stm])).toBeNull()
  })
})
