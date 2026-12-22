import { discardMockExamMutation, getMockExamOverviewQueryKey } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useDiscardMockExam() {
  const queryClient = useQueryClient()

  return useMutation({
    ...discardMockExamMutation(),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: getMockExamOverviewQueryKey() }),
  })
}
