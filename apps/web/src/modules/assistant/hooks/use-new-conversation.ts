import {
  clearAssistantTurnsMutation,
  getAssistantTurnsQueryKey,
  listAssistantConversationsQueryKey,
} from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useAssistant } from './use-assistant'

interface StartConversationOptions {
  onStart?: () => void
}

export function useNewConversation() {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const { askTutor, startOver } = useAssistant()
  const clearTurns = useMutation({
    ...clearAssistantTurnsMutation(),
    onMutate: startOver,
    onSuccess: () => {
      queryClient.setQueryData(getAssistantTurnsQueryKey(), [])
      return queryClient.invalidateQueries({ queryKey: listAssistantConversationsQueryKey() })
    },
  })

  return {
    isStarting: clearTurns.isPending,
    isError: clearTurns.isError,
    startConversation: (message?: string, { onStart }: StartConversationOptions = {}) =>
      clearTurns.mutate(
        {},
        {
          onSuccess: () => {
            onStart?.()
            if (message) askTutor.mutate(message)
            navigate({ to: '/assistant' })
          },
        },
      ),
  }
}
