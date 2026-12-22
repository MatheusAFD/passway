import {
  ensureStudyWeekQueryKey,
  getPracticeProgressQueryKey,
  getStudyGoalQueryKey,
  setStudyGoalMutation,
} from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useSetStudyGoal() {
  const queryClient = useQueryClient()

  return useMutation({
    ...setStudyGoalMutation(),
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: getStudyGoalQueryKey() }),
        queryClient.invalidateQueries({ queryKey: getPracticeProgressQueryKey() }),
        queryClient.invalidateQueries({ queryKey: ensureStudyWeekQueryKey() }),
      ]),
  })
}
