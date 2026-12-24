import { useIdempotencyKey } from '@/common/hooks/use-idempotency-key'
import { type SubmitAnswerRequest, submitAnswer } from '@repo/api-types'
import { ensureStudyWeekQueryKey, getPracticeProgressQueryKey } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useSubmitAnswer() {
  const queryClient = useQueryClient()
  const idempotencyKey = useIdempotencyKey()

  return useMutation({
    mutationFn: async (body: SubmitAnswerRequest) => {
      const headers = idempotencyKey.getHeaders(body)
      const { data } = await submitAnswer({ body, headers, throwOnError: true })
      return data
    },
    onSuccess: () => {
      idempotencyKey.renew()
      return Promise.all([
        queryClient.invalidateQueries({ queryKey: getPracticeProgressQueryKey() }),
        queryClient.invalidateQueries({ queryKey: ensureStudyWeekQueryKey() }),
      ])
    },
  })
}
