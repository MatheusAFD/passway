import { describe, expect, it } from 'vitest'
import {
  formatDayHeading,
  formatDuration,
  formatForecast,
  formatMissedDay,
  formatRestrictionDay,
  formatSessionSteps,
  formatWeekRange,
} from './format'

describe('formatDuration', () => {
  it.each([
    [45, '45 min'],
    [60, '1h'],
    [65, '1h05'],
    [210, '3h30'],
  ])('formats %d minutes as %s', (minutes, expected) => {
    expect(formatDuration(minutes)).toBe(expected)
  })
})

describe('formatWeekRange', () => {
  it('names the month once', () => {
    expect(formatWeekRange('2026-12-21', '2026-12-27')).toBe('21 a 27 de dezembro')
  })

  it('names both months when the week crosses them', () => {
    expect(formatWeekRange('2026-12-28', '2027-01-03')).toBe('28 de dezembro a 3 de janeiro')
  })
})

describe('formatDayHeading', () => {
  it('highlights today', () => {
    expect(formatDayHeading('2026-12-23', '2026-12-23')).toBe('Hoje, quarta')
  })

  it('shows the date of the other days', () => {
    expect(formatDayHeading('2026-12-26', '2026-12-23')).toBe('Sábado, 26/12')
  })
})

describe('formatRestrictionDay', () => {
  it.each([
    [{ dayOfWeek: 'Thursday', date: null } as const, 'Toda quinta'],
    [{ dayOfWeek: 'Sunday', date: null } as const, 'Todo domingo'],
    [{ dayOfWeek: null, date: '2026-12-24' } as const, '24/12/2026'],
  ])('formats %o as %s', (restriction, expected) => {
    expect(formatRestrictionDay(restriction)).toBe(expected)
  })
})

describe('formatMissedDay', () => {
  it('mentions yesterday', () => {
    expect(formatMissedDay('2026-12-22', '2026-12-23')).toBe(
      'Ontem não rolou, tudo bem. Já reorganizei a semana.',
    )
  })

  it('does not count the days', () => {
    expect(formatMissedDay('2026-12-21', '2026-12-23')).toBe(
      'Nem tudo rolou nos últimos dias, tudo bem. Já reorganizei a semana.',
    )
  })
})

describe('formatForecast', () => {
  const examDate = '2027-06-20'

  it('says how much of the exam fits', () => {
    expect(
      formatForecast(
        { freeMinutes: 5430, coveredTopics: 47, totalTopics: 53, coveredShare: 0.94 },
        examDate,
      ),
    ).toBe(
      'Até 20/06/2027 você tem cerca de 90 horas. Cabem 47 dos 53 assuntos, que somam 94% da prova.',
    )
  })

  it('says when everything fits', () => {
    expect(
      formatForecast(
        { freeMinutes: 6000, coveredTopics: 53, totalTopics: 53, coveredShare: 1 },
        examDate,
      ),
    ).toBe('Até 20/06/2027 você tem cerca de 100 horas. Cabem todos os 53 assuntos.')
  })

  it('handles a single topic and little time', () => {
    expect(
      formatForecast(
        { freeMinutes: 90, coveredTopics: 1, totalTopics: 53, coveredShare: 0.1 },
        examDate,
      ),
    ).toBe('Até 20/06/2027 você tem 1h30. Cabe 1 dos 53 assuntos, que soma 10% da prova.')
  })

  it('is honest when nothing fits', () => {
    expect(
      formatForecast(
        { freeMinutes: 0, coveredTopics: 0, totalTopics: 53, coveredShare: 0 },
        examDate,
      ),
    ).toBe('Até 20/06/2027 não sobrou horário livre para nenhum dos 53 assuntos.')
  })
})

describe('formatSessionSteps', () => {
  it.each([
    [30, 10, '30 min de leitura, depois 10 questões'],
    [48, 1, '48 min de leitura, depois 1 questão'],
    [50, 0, '50 min de leitura'],
  ])('formats %d minutes and %d questions', (readingMinutes, questionCount, expected) => {
    expect(formatSessionSteps({ readingMinutes, questionCount })).toBe(expected)
  })
})
