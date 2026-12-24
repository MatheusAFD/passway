import { useIdempotencyKey } from '@/common/hooks/use-idempotency-key'
import { refreshStudyPlan } from '@/modules/study-plan/utils/refresh-study-plan'
import { type SubmitAnswerRequest, submitAnswer } from '@repo/api-types'
import { getStudySessionQueryKey } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

interface UseAnswerSessionQuestionParams {
  sessionId: string
}

export function useAnswerSessionQuestion({ sessionId }: UseAnswerSessionQuestionParams) {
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
        queryClient.invalidateQueries({
          queryKey: getStudySessionQueryKey({ path: { id: sessionId } }),
        }),
        refreshStudyPlan(queryClient),
      ])
    },
  })
}
