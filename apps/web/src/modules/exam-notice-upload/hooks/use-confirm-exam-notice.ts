import { refreshStudyPlan } from '@/modules/study-plan/utils/refresh-study-plan'
import { confirmExamNoticeMutation, listExamNoticesQueryKey } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useConfirmExamNotice() {
  const queryClient = useQueryClient()

  return useMutation({
    ...confirmExamNoticeMutation(),
    retry: false,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: listExamNoticesQueryKey() })
      refreshStudyPlan(queryClient)
    },
  })
}
