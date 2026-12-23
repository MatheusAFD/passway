import { refreshStudyPlan } from '@/modules/study-plan/utils/refresh-study-plan'
import { saveStudyGoalMutation } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useSaveStudyGoal() {
  const queryClient = useQueryClient()

  return useMutation({
    ...saveStudyGoalMutation(),
    onSuccess: () => refreshStudyPlan(queryClient),
  })
}
