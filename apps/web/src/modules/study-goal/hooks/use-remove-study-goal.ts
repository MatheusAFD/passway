import { refreshStudyPlan } from '@/modules/study-plan/utils/refresh-study-plan'
import { removeStudyGoalMutation } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useRemoveStudyGoal() {
  const queryClient = useQueryClient()

  return useMutation({
    ...removeStudyGoalMutation(),
    onSuccess: () => refreshStudyPlan(queryClient),
  })
}
