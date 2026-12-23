import { describe, expect, it } from 'vitest'
import { availabilitySchema, createRoutineSchema, restrictionSchema } from './study-plan.schema'

function messages(result: { success: boolean; error?: { issues: { message: string }[] } }) {
  return result.error?.issues.map((issue) => issue.message) ?? []
}

describe('availabilitySchema', () => {
  it.each([
    [{ days: [], startsAt: '19:00', endsAt: '20:00' }, 'Escolha ao menos um dia'],
    [{ days: ['Monday'], startsAt: '', endsAt: '20:00' }, 'Informe o horário'],
    [
      { days: ['Monday'], startsAt: '20:00', endsAt: '19:00' },
      'O fim precisa ser depois do início',
    ],
    [
      { days: ['Monday'], startsAt: '19:00', endsAt: '19:24' },
      'Reserve ao menos 25 minutos seguidos',
    ],
  ])('rejects %o', (value, expected) => {
    expect(messages(availabilitySchema.safeParse(value))).toEqual([expected])
  })

  it('accepts several days', () => {
    const value = { days: ['Monday', 'Wednesday'], startsAt: '19:00', endsAt: '19:25' }

    expect(availabilitySchema.safeParse(value).success).toBe(true)
  })
})

describe('restrictionSchema', () => {
  const empty = {
    repeat: 'Weekly',
    days: [],
    date: '',
    isAllDay: false,
    startsAt: '',
    endsAt: '',
  }

  it('asks only for what is on screen', () => {
    expect(messages(restrictionSchema.safeParse({ ...empty, isAllDay: true }))).toEqual([
      'Escolha ao menos um dia',
    ])
    expect(
      messages(restrictionSchema.safeParse({ ...empty, repeat: 'Once', isAllDay: true })),
    ).toEqual(['Escolha a data'])
  })

  it('checks the time unless it is the whole day', () => {
    const value = { ...empty, days: ['Friday'], startsAt: '16:00', endsAt: '14:00' }

    expect(messages(restrictionSchema.safeParse(value))).toEqual([
      'O fim precisa ser depois do início',
    ])
    expect(restrictionSchema.safeParse({ ...value, isAllDay: true }).success).toBe(true)
  })
})

describe('createRoutineSchema', () => {
  const schema = createRoutineSchema('2026-12-22')
  const availability = [{ dayOfWeek: 'Monday', startsAt: '19:00:00', endsAt: '20:00:00' }]

  it.each([
    ['', 'Escolha a data da prova'],
    ['2026-12-21', 'Essa data já passou'],
  ])('rejects the exam date "%s"', (examDate, expected) => {
    expect(
      messages(
        schema.safeParse({
          exams: [{ slug: 'exemplo', examDate }],
          availability,
          restrictions: [],
        }),
      ),
    ).toEqual([expected])
  })

  it('needs at least one free time', () => {
    const value = {
      exams: [{ slug: 'exemplo', examDate: '2026-12-22' }],
      availability: [],
      restrictions: [],
    }

    expect(messages(schema.safeParse(value))).toEqual(['Adicione ao menos um horário livre'])
  })
})
