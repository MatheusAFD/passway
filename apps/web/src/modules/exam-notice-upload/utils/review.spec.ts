import { describe, expect, it } from 'vitest'
import { review } from './fixtures'
import {
  type ReviewAction,
  buildReviewState,
  countSubjectQuestions,
  formatSummary,
  getChoiceValue,
  groupRows,
  parseChoice,
  reviewReducer,
} from './review'

const initial = buildReviewState(review)

describe('buildReviewState', () => {
  it('keeps one row for each topic and one for an item without topics', () => {
    const rows = initial.subjects.flatMap(({ items }) => items.flatMap((item) => item.rows))

    expect(rows.map(({ key }) => key)).toEqual(['i1:0', 'i2:0', 'i3:0', 'i4:0', 'i4:1'])
    expect(rows.map((row) => getChoiceValue(row))).toEqual([
      'suggestion',
      'suggestion',
      '',
      'suggestion',
      'suggestion',
    ])
  })

  it('writes the numbers as text to be edited', () => {
    expect(initial.subjects[0]).toMatchObject({ questionCount: '10', weight: '1' })
  })
})

describe('groupRows', () => {
  it.each([
    ['left-out', [['Língua Portuguesa', ['i3:0']]]],
    [
      'Same',
      [
        ['Língua Portuguesa', ['i1:0']],
        ['Direito Administrativo', ['i4:1']],
      ],
    ],
    ['Similar', [['Língua Portuguesa', ['i2:0']]]],
    ['New', [['Direito Administrativo', ['i4:0']]]],
  ] as const)('lists the %s rows by subject', (group, expected) => {
    const subjects = groupRows(initial.subjects, group)

    expect(
      subjects.map(({ subject, entries }) => [subject.name, entries.map(({ row }) => row.key)]),
    ).toEqual(expected)
  })

  it('keeps a row in its place after the choice changes', () => {
    const state = reviewReducer(initial, {
      type: 'choose',
      rowKey: 'i2:0',
      choice: { kind: 'new' },
      knownName: 'Pontuação',
    })

    expect(groupRows(state.subjects, 'Similar')[0]?.entries).toHaveLength(1)
  })
})

describe('parseChoice', () => {
  const suggestion = initial.subjects[0]?.items[0]?.rows[0]?.suggestion ?? null

  it.each([
    ['suggestion', { kind: 'suggestion' }],
    ['new', { kind: 'new' }],
    ['not-content', { kind: 'not-content' }],
    ['known:pontuacao', { kind: 'known', slug: 'pontuacao' }],
    ['known:crase', { kind: 'suggestion' }],
  ])('reads %s', (value, expected) => {
    expect(parseChoice(value, suggestion)).toEqual(expected)
  })
})

describe('reviewReducer', () => {
  it('offers the known name when a match becomes a new topic', () => {
    const state = reviewReducer(initial, {
      type: 'choose',
      rowKey: 'i1:0',
      choice: { kind: 'new' },
      knownName: 'Crase',
    })

    expect(state.subjects[0]?.items[0]?.rows[0]?.name).toBe('Crase')
  })

  it('gives back the choice made before it was marked as not content', () => {
    const actions: ReviewAction[] = [
      { type: 'choose', rowKey: 'i2:0', choice: { kind: 'new' }, knownName: '' },
      { type: 'choose', rowKey: 'i2:0', choice: { kind: 'not-content' }, knownName: '' },
      { type: 'undo', rowKey: 'i2:0' },
    ]
    const state = actions.reduce(reviewReducer, initial)

    expect(state.subjects[0]?.items[1]?.rows[0]?.choice).toEqual({ kind: 'new' })
  })

  it('leaves untouched items as they were', () => {
    const state = reviewReducer(initial, { type: 'rename', rowKey: 'i4:0', name: 'Atos' })

    expect(state.subjects[0]).toBe(initial.subjects[0])
    expect(state.subjects[1]?.items[0]?.rows[1]).toBe(initial.subjects[1]?.items[0]?.rows[1])
  })

  it('stops estimating a number of questions the person typed', () => {
    const state = reviewReducer(initial, { type: 'set-questions', subjectId: 's1', value: '12' })

    expect(state.subjects[0]).toMatchObject({
      questionCount: '12',
      isQuestionCountEstimated: false,
    })
  })

  it('gives back the choices of a subject that is content again', () => {
    const skipped = reviewReducer(initial, {
      type: 'skip-subject',
      subjectId: 's2',
      isSkipped: true,
    })
    const restored = reviewReducer(skipped, {
      type: 'skip-subject',
      subjectId: 's2',
      isSkipped: false,
    })

    expect(countSubjectQuestions(skipped.subjects)).toBe(10)
    expect(countSubjectQuestions(restored.subjects)).toBe(30)
  })
})

describe('formatSummary', () => {
  it('counts what will be added', () => {
    expect(formatSummary(initial.subjects)).toBe('2 iguais, 1 parecido, 1 novo, 1 ficou de fora')
  })

  it('counts what was marked as not content', () => {
    const state = reviewReducer(initial, { type: 'skip-subject', subjectId: 's2', isSkipped: true })

    expect(formatSummary(state.subjects)).toBe(
      '1 igual, 1 parecido, 1 ficou de fora, 2 não são conteúdo',
    )
  })
})
