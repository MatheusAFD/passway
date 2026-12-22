import {
  ensureStudyWeekQueryKey,
  getStudyRoutineOptions,
  setStudyRoutineMutation,
} from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useSetStudyRoutine() {
  const queryClient = useQueryClient()

  return useMutation({
    ...setStudyRoutineMutation(),
    onSuccess: (routine) => {
      queryClient.setQueryData(getStudyRoutineOptions().queryKey, routine)
      return queryClient.invalidateQueries({ queryKey: ensureStudyWeekQueryKey() })
    },
  })
}
