import { HttpStatusCodes } from '@/common/constants/http-status-code'
import type { ApiError } from '@/services/error'
import type { MeResponse } from '@repo/api-types'
import { redirect } from '@tanstack/react-router'

export function resolveSession([error, session]: [ApiError | null, MeResponse | null]): MeResponse {
  if (error && error.status !== HttpStatusCodes.UNAUTHORIZED) throw error
  if (!session) throw redirect({ to: '/auth/sign-in' })
  return session
}
