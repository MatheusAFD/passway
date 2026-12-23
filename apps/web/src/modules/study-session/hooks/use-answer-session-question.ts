import { refreshStudyPlan } from '@/modules/study-plan/utils/refresh-study-plan'
import { getStudySessionQueryKey, submitAnswerMutation } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

interface UseAnswerSessionQuestionParams {
  sessionId: string
}

export function useAnswerSessionQuestion({ sessionId }: UseAnswerSessionQuestionParams) {
  const queryClient = useQueryClient()

  return useMutation({
    ...submitAnswerMutation(),
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({
          queryKey: getStudySessionQueryKey({ path: { id: sessionId } }),
        }),
        refreshStudyPlan(queryClient),
      ]),
  })
}
