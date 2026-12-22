import { describe, expect, it } from 'vitest'
import { describeFullExam, describeShortExam, describeSubmission } from './describe'

const fullExam = {
  questionCount: 120,
  durationMinutes: 210,
  officialDurationMinutes: null,
  wrongAnswerPenalty: 1,
  unusableCount: 0,
  answeredCount: 0,
}

describe('describeFullExam', () => {
  it('shows one line when there is nothing to warn about', () => {
    expect(describeFullExam(fullExam)).toEqual(['120 questões · 3h30 · errada desconta 1 ponto'])
  })

  it('explains the shorter time, the missing questions and the known ones', () => {
    const exam = { ...fullExam, officialDurationMinutes: 270, unusableCount: 1, answeredCount: 5 }

    expect(describeFullExam(exam).slice(1)).toEqual([
      'No dia eram 4h30, contando a discursiva, que não está aqui.',
      '1 questão de fora, porque depende de figura.',
      'Você já respondeu 5 destas questões, então a nota pode sair maior.',
    ])
  })
})

describe('describeShortExam', () => {
  it.each([
    [[], ['14 min']],
    [
      ['Português', 'Direito'],
      ['14 min', 'Faltam questões de Português, Direito. Outras matérias completam.'],
    ],
  ])('with %o running short shows %o', (scarceSubjects, expected) => {
    expect(describeShortExam({ durationMinutes: 14, scarceSubjects })).toEqual(expected)
  })
})

describe('describeSubmission', () => {
  it.each([
    [0, 0, 'Você respondeu tudo. Depois de entregar, não dá para mudar.'],
    [1, 0, 'Você deixou 1 questão em branco. Depois de entregar, não dá para mudar.'],
    [
      0,
      2,
      'Você respondeu tudo. 2 questões sem salvar: volte e salve de novo. Depois de entregar, não dá para mudar.',
    ],
  ])('explains %d blank and %d unsaved', (blankCount, failedCount, expected) => {
    expect(describeSubmission(blankCount, failedCount)).toBe(expected)
  })
})
