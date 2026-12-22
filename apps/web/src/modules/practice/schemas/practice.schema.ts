import { z } from 'zod'

export const practiceSearchSchema = z.object({
  subject: z.string().optional(),
  topic: z.string().optional(),
  mode: z.enum(['New', 'Wrong']).optional().catch(undefined),
})

export type PracticeSearch = z.infer<typeof practiceSearchSchema>
