import { clearAssistantTurnsMutation, getAssistantTurnsQueryKey } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useClearAssistantTurns() {
  const queryClient = useQueryClient()

  return useMutation({
    ...clearAssistantTurnsMutation(),
    onSuccess: () => queryClient.setQueryData(getAssistantTurnsQueryKey(), []),
  })
}
