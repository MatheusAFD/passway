import {
  ensureStudyWeekQueryKey,
  getPracticeProgressQueryKey,
  submitAnswerMutation,
} from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useSubmitAnswer() {
  const queryClient = useQueryClient()

  return useMutation({
    ...submitAnswerMutation(),
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: getPracticeProgressQueryKey() }),
        queryClient.invalidateQueries({ queryKey: ensureStudyWeekQueryKey() }),
      ]),
  })
}
