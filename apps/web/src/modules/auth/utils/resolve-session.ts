import { HttpStatusCodes } from '@/common/constants/http-status-code'
import type { MeResponse, ProblemDetails } from '@repo/api-types'
import { redirect } from '@tanstack/react-router'

type SessionResult = {
  data?: MeResponse
  error?: ProblemDetails
}

export function resolveSession({ data: session, error }: SessionResult): MeResponse {
  const isSignedOut = error?.status === HttpStatusCodes.UNAUTHORIZED
  if (error && !isSignedOut) throw error
  if (!session) throw redirect({ to: '/auth/sign-in' })
  return session
}
