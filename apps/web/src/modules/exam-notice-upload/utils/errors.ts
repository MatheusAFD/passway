import { HttpStatusCodes } from '@/common/constants/http-status-code'
import type { HttpValidationProblemDetails } from '@repo/api-types'

export function explainError(
  { status, detail, errors }: HttpValidationProblemDetails,
  explainedStatuses: number[],
  fallback: string,
): string {
  const isExplained = !!status && explainedStatuses.includes(status) && !errors
  return isExplained && detail ? detail : fallback
}

export function isAboutAiAccount({ status, detail }: HttpValidationProblemDetails): boolean {
  return status === HttpStatusCodes.CONFLICT && !!detail?.includes('Conectar IA')
}
