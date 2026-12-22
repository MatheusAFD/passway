import type { ApiError } from '@/services/error'
import { practiceProgressQueryKey } from '@/services/http/practice/use-practice-service'
import { studyWeekQueryKey } from '@/services/http/study-plan/use-study-plan-service'
import type { Options, SetStudyGoalData, StudyGoalResponse } from '@repo/api-types'
import { getStudyGoalQueryKey, setStudyGoalMutation } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useSetStudyGoal() {
  const queryClient = useQueryClient()

  return useMutation<StudyGoalResponse, ApiError, Options<SetStudyGoalData>>({
    ...setStudyGoalMutation(),
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: getStudyGoalQueryKey() }),
        queryClient.invalidateQueries({ queryKey: [practiceProgressQueryKey] }),
        queryClient.invalidateQueries({ queryKey: [studyWeekQueryKey] }),
      ]),
  })
}
