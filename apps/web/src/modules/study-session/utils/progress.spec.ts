import { describe, expect, it } from 'vitest'
import { findNextQuestion, summarizeAnswers } from './progress'

type SessionQuestion = Parameters<typeof findNextQuestion>[0]['questions'][number]

function createQuestion(position: number, isCorrect?: boolean): SessionQuestion {
  return {
    position,
    result: isCorrect === undefined ? null : { isCorrect, correctChoice: 'C' },
  }
}

function createSession(...questions: SessionQuestion[]) {
  return { questions }
}

describe('findNextQuestion', () => {
  it('goes to the first one without an answer', () => {
    const session = createSession(createQuestion(1, true), createQuestion(2), createQuestion(3))

    expect(findNextQuestion(session)?.position).toBe(2)
  })

  it('goes forward from the current one before going back to a skipped one', () => {
    const session = createSession(createQuestion(1), createQuestion(2, false), createQuestion(3))

    expect(findNextQuestion(session, 2)?.position).toBe(3)
    expect(findNextQuestion(session, 3)?.position).toBe(1)
  })

  it('offers the current one again when it is the only one left', () => {
    const session = createSession(createQuestion(1, true), createQuestion(2))

    expect(findNextQuestion(session, 2)?.position).toBe(2)
  })

  it('has nowhere to go when all are answered', () => {
    expect(findNextQuestion(createSession(createQuestion(1, true)), 1)).toBeUndefined()
    expect(findNextQuestion(createSession())).toBeUndefined()
  })
})

describe('summarizeAnswers', () => {
  it('counts what was answered and what was right', () => {
    const session = createSession(
      createQuestion(1, true),
      createQuestion(2, false),
      createQuestion(3),
    )

    expect(summarizeAnswers(session)).toEqual({ total: 3, answered: 2, correct: 1 })
  })
})
