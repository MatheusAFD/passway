import { describe, expect, it } from 'vitest'
import { buildConfirmation, describeMissing } from './confirmation'
import { review } from './fixtures'
import { type ReviewAction, buildReviewState, reviewReducer } from './review'

function apply(...actions: ReviewAction[]) {
  return actions.reduce(reviewReducer, buildReviewState(review))
}

const leaveOut: ReviewAction = {
  type: 'choose',
  rowKey: 'i3:0',
  choice: { kind: 'not-content' },
  knownName: '',
}

describe('describeMissing', () => {
  it('asks to decide what was left out', () => {
    expect(describeMissing(apply())).toBe('Falta decidir 1 item que ficou de fora.')
  })

  it('says everything that is missing', () => {
    const state = apply(
      { type: 'rename', rowKey: 'i4:0', name: 'A' },
      { type: 'set-rule', field: 'name', value: '' },
      { type: 'set-questions', subjectId: 's1', value: '' },
      { type: 'set-weight', subjectId: 's2', value: '0' },
    )

    expect(describeMissing(state)).toBe(
      'Falta decidir 1 item que ficou de fora, o nome de 1 assunto novo, o nome da prova, as questões de 1 matéria e o peso de 1 matéria.',
    )
  })

  it('asks for at least one question', () => {
    const state = apply(
      leaveOut,
      { type: 'set-questions', subjectId: 's1', value: '0' },
      { type: 'set-questions', subjectId: 's2', value: '0' },
    )

    expect(describeMissing(state)).toBe('Falta pelo menos uma questão na prova.')
  })

  it('has nothing to say when the review is complete', () => {
    expect(describeMissing(apply(leaveOut))).toBeNull()
  })
})

describe('buildConfirmation', () => {
  it('is not built while something is missing', () => {
    expect(buildConfirmation('review-1', apply())).toBeNull()
  })

  it('sends every subject and item with what was chosen', () => {
    const request = buildConfirmation('review-1', apply(leaveOut))

    expect(request?.reviewId).toBe('review-1')
    expect(request?.subjects).toEqual([
      {
        id: 's1',
        questionCount: 10,
        isQuestionCountEstimated: true,
        weight: 1,
        items: [
          { id: 'i1', isNotContent: false, topics: [{ match: 'Same', slug: 'crase', name: null }] },
          {
            id: 'i2',
            isNotContent: false,
            topics: [{ match: 'Similar', slug: 'pontuacao', name: 'Pontuação avançada' }],
          },
          { id: 'i3', isNotContent: true, topics: [] },
        ],
      },
      {
        id: 's2',
        questionCount: 20,
        isQuestionCountEstimated: false,
        weight: 2,
        items: [
          {
            id: 'i4',
            isNotContent: false,
            topics: [
              { match: 'New', slug: null, name: 'Atos administrativos' },
              { match: 'Same', slug: 'licitacoes', name: null },
            ],
          },
        ],
      },
    ])
  })

  it('removes only the topic marked as not content', () => {
    const state = apply(leaveOut, {
      type: 'choose',
      rowKey: 'i4:0',
      choice: { kind: 'not-content' },
      knownName: '',
    })

    expect(buildConfirmation('review-1', state)?.subjects[1]?.items[0]).toEqual({
      id: 'i4',
      isNotContent: false,
      topics: [{ match: 'Same', slug: 'licitacoes', name: null }],
    })
  })

  it('still sends a subject without content, with no questions', () => {
    const state = apply(leaveOut, { type: 'skip-subject', subjectId: 's2', isSkipped: true })

    expect(buildConfirmation('review-1', state)?.subjects[1]).toMatchObject({
      id: 's2',
      questionCount: 0,
      weight: 2,
      items: [{ id: 'i4', isNotContent: true, topics: [] }],
    })
  })

  it('sends a repeated choice once', () => {
    const state = apply(leaveOut, {
      type: 'choose',
      rowKey: 'i4:0',
      choice: { kind: 'known', slug: 'licitacoes' },
      knownName: 'Licitações',
    })

    expect(buildConfirmation('review-1', state)?.subjects[1]?.items[0]?.topics).toHaveLength(1)
  })
})
