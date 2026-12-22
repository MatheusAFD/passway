import {
  getAiAccountsOptions,
  getAiAccountsQueryKey,
  selectAiAccountMutation,
} from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useSelectAiAccount() {
  const queryClient = useQueryClient()

  return useMutation({
    ...selectAiAccountMutation(),
    scope: { id: 'select-ai-account' },
    onSuccess: (_, { body }) => {
      queryClient.setQueryData(
        getAiAccountsOptions().queryKey,
        (accounts) => accounts && { ...accounts, selected: body.provider },
      )
    },
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey: getAiAccountsQueryKey() })
    },
  })
}
