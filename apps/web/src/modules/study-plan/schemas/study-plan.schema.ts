import type { AvailableTimeRequest, DayOfWeek, TimeRestrictionRequest } from '@repo/api-types'
import { z } from 'zod'
import { toMinutes } from '../utils/routine'

const SHORTEST_SESSION = 25

const daysOfWeek = [
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
  'Sunday',
] as const satisfies DayOfWeek[]

const requiredTime = z.string().min(1, 'Informe o horário')
const endBeforeStart = 'O fim precisa ser depois do início'

export const availabilitySchema = z
  .object({
    days: z.array(z.enum(daysOfWeek)).min(1, 'Escolha ao menos um dia'),
    startsAt: requiredTime,
    endsAt: requiredTime,
  })
  .superRefine(({ startsAt, endsAt }, context) => {
    const minutes = toMinutes(endsAt) - toMinutes(startsAt)
    if (minutes <= 0) {
      context.addIssue({ code: 'custom', path: ['endsAt'], message: endBeforeStart })
    } else if (minutes < SHORTEST_SESSION) {
      context.addIssue({
        code: 'custom',
        path: ['endsAt'],
        message: `Reserve ao menos ${SHORTEST_SESSION} minutos seguidos`,
      })
    }
  })

export type AvailabilityForm = z.infer<typeof availabilitySchema>

export const restrictionSchema = z
  .object({
    repeat: z.enum(['Weekly', 'Once']),
    days: z.array(z.enum(daysOfWeek)),
    date: z.string(),
    isAllDay: z.boolean(),
    startsAt: z.string(),
    endsAt: z.string(),
  })
  .superRefine(({ repeat, days, date, isAllDay, startsAt, endsAt }, context) => {
    function reject(path: string, message: string) {
      context.addIssue({ code: 'custom', path: [path], message })
    }

    if (repeat === 'Weekly' && days.length === 0) reject('days', 'Escolha ao menos um dia')
    if (repeat === 'Once' && !date) reject('date', 'Escolha a data')
    if (isAllDay) return
    if (!startsAt) reject('startsAt', 'Informe o horário')
    if (!endsAt) reject('endsAt', 'Informe o horário')
    if (startsAt && endsAt && endsAt <= startsAt) reject('endsAt', endBeforeStart)
  })

export type RestrictionForm = z.infer<typeof restrictionSchema>

export function createRoutineSchema(today: string) {
  return z.object({
    examDate: z
      .string()
      .min(1, 'Escolha a data da prova')
      .refine((date) => !date || date >= today, 'Essa data já passou'),
    availability: z
      .array(z.custom<AvailableTimeRequest>())
      .min(1, 'Adicione ao menos um horário livre'),
    restrictions: z.array(z.custom<TimeRestrictionRequest>()),
  })
}

export type RoutineForm = z.infer<ReturnType<typeof createRoutineSchema>>
