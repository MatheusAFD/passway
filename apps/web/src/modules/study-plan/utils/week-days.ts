import type { DayOfWeek } from '@repo/api-types'

export const weekDays: { value: DayOfWeek; name: string; every: string }[] = [
  { value: 'Monday', name: 'Segunda', every: 'Toda segunda' },
  { value: 'Tuesday', name: 'Terça', every: 'Toda terça' },
  { value: 'Wednesday', name: 'Quarta', every: 'Toda quarta' },
  { value: 'Thursday', name: 'Quinta', every: 'Toda quinta' },
  { value: 'Friday', name: 'Sexta', every: 'Toda sexta' },
  { value: 'Saturday', name: 'Sábado', every: 'Todo sábado' },
  { value: 'Sunday', name: 'Domingo', every: 'Todo domingo' },
]

export function getWeekDay(value: DayOfWeek) {
  return weekDays.find((day) => day.value === value) ?? weekDays[0]
}
