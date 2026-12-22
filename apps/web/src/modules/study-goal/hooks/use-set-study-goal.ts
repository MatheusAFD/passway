import type { ApiError } from '@/services/error'
import type { Options, SetStudyGoalData, StudyGoalResponse } from '@repo/api-types'
import {
  ensureStudyWeekQueryKey,
  getPracticeProgressQueryKey,
  getStudyGoalQueryKey,
  setStudyGoalMutation,
} from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useSetStudyGoal() {
  const queryClient = useQueryClient()

  return useMutation<StudyGoalResponse, ApiError, Options<SetStudyGoalData>>({
    ...setStudyGoalMutation(),
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: getStudyGoalQueryKey() }),
        queryClient.invalidateQueries({ queryKey: getPracticeProgressQueryKey() }),
        queryClient.invalidateQueries({ queryKey: ensureStudyWeekQueryKey() }),
      ]),
  })
}
