import { refreshStudyPlan } from '@/modules/study-plan/utils/refresh-study-plan'
import { listExamNoticesQueryKey, removeExamNoticeMutation } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useRemoveExamNotice() {
  const queryClient = useQueryClient()

  return useMutation({
    ...removeExamNoticeMutation(),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: listExamNoticesQueryKey() })
      refreshStudyPlan(queryClient)
    },
  })
}
