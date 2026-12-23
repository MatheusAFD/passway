import type { CreateStudySessionRequest } from '@repo/api-types'

const suggestedMinutes = 40

export function toExtraMinutes(
  minutes: number | null | undefined,
): CreateStudySessionRequest['minutes'] {
  return minutes === 15 || minutes === 60 ? minutes : suggestedMinutes
}
