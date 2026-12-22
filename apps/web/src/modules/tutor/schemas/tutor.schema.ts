import type { AskTutorRequest } from '@repo/api-types'
import { z } from 'zod'

export const maxMessageLength = 1000

export const askTutorSchema = z.object({
  message: z.string().trim().min(1, 'Escreva sua dúvida').max(maxMessageLength),
}) satisfies z.ZodType<AskTutorRequest>
