import { completeStudySession, undoStudySessionCompletion } from '@repo/api-types'
import { ensureStudyWeekQueryKey } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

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
    // Also after a failure: a session is refused when its week is over.
    onSettled: () => queryClient.invalidateQueries({ queryKey: ensureStudyWeekQueryKey() }),
  })
}
