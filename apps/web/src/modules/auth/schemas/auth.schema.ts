import type { MagicLinkRequest } from '@repo/api-types'
import { z } from 'zod'

export const signInSchema = z.object({
  email: z.string().min(1, 'Digite seu e-mail').email('E-mail inválido'),
}) satisfies z.ZodType<MagicLinkRequest>
