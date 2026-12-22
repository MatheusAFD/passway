import {
  ensureStudyWeekQueryKey,
  getMockExamOverviewQueryKey,
  getPracticeProgressQueryKey,
  submitMockExamMutation,
} from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { getSaveQueue } from '../utils/save-queue'

export function useSubmitMockExam(id: string) {
  const queryClient = useQueryClient()

  return useMutation({
    ...submitMockExamMutation(),
    ...getSaveQueue(id),
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: getMockExamOverviewQueryKey() }),
        queryClient.invalidateQueries({ queryKey: getPracticeProgressQueryKey() }),
        queryClient.invalidateQueries({ queryKey: ensureStudyWeekQueryKey() }),
      ]),
  })
}
