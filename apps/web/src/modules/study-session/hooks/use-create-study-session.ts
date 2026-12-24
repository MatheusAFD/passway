import { useIdempotencyKey } from '@/common/hooks/use-idempotency-key'
import { refreshStudyPlan } from '@/modules/study-plan/utils/refresh-study-plan'
import { type CreateStudySessionRequest, createStudySession } from '@repo/api-types'
import { getStudySessionOptions } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useCreateStudySession() {
  const queryClient = useQueryClient()
  const idempotencyKey = useIdempotencyKey()

  return useMutation({
    mutationFn: async (body: CreateStudySessionRequest) => {
      const headers = idempotencyKey.getHeaders(body)
      const { data } = await createStudySession({ body, headers, throwOnError: true })
      return data
    },
    onSuccess: (session) => {
      idempotencyKey.renew()
      queryClient.setQueryData(
        getStudySessionOptions({ path: { id: session.id } }).queryKey,
        session,
      )
      return refreshStudyPlan(queryClient)
    },
  })
}
