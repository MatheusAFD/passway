import { getMockExamOverviewQueryKey, startMockExamMutation } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useStartMockExam() {
  const queryClient = useQueryClient()

  return useMutation({
    ...startMockExamMutation(),
    onSettled: () => queryClient.invalidateQueries({ queryKey: getMockExamOverviewQueryKey() }),
  })
}
