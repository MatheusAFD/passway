import { completeStudySession, undoStudySessionCompletion } from '@repo/api-types'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { refreshStudyPlan } from '../utils/refresh-study-plan'

type SetSessionCompletedParams = {
  id: string
  isCompleted: boolean
}

export function useSetSessionCompleted() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ id, isCompleted }: SetSessionCompletedParams) => {
      const setCompletion = isCompleted ? completeStudySession : undoStudySessionCompletion
      return setCompletion({ path: { id }, throwOnError: true })
    },
    onSettled: () => refreshStudyPlan(queryClient),
  })
}
