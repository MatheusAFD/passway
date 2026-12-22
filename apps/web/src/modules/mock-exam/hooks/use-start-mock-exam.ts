import { getMockExamOverviewQueryKey, startMockExamMutation } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useStartMockExam() {
  const queryClient = useQueryClient()

  return useMutation({
    ...startMockExamMutation(),
    // Also after a failure: starting is refused when another tab has already started one.
    onSettled: () => queryClient.invalidateQueries({ queryKey: getMockExamOverviewQueryKey() }),
  })
}
