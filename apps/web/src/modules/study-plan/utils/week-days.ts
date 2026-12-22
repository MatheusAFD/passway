import type { DayOfWeek } from '@repo/api-types'

export const daysOfWeek = [
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
  'Sunday',
] as const satisfies DayOfWeek[]

export const weekDays: Record<DayOfWeek, { name: string; every: string }> = {
  Monday: { name: 'Segunda', every: 'Toda segunda' },
  Tuesday: { name: 'Terça', every: 'Toda terça' },
  Wednesday: { name: 'Quarta', every: 'Toda quarta' },
  Thursday: { name: 'Quinta', every: 'Toda quinta' },
  Friday: { name: 'Sexta', every: 'Toda sexta' },
  Saturday: { name: 'Sábado', every: 'Todo sábado' },
  Sunday: { name: 'Domingo', every: 'Todo domingo' },
}
