import {
  discardExamNoticeDraftMutation,
  getExamNoticeDraftQueryKey,
} from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useDiscardDraft() {
  const queryClient = useQueryClient()

  return useMutation({
    ...discardExamNoticeDraftMutation(),
    onSuccess: () => queryClient.resetQueries({ queryKey: getExamNoticeDraftQueryKey() }),
  })
}
