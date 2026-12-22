import type { ApiError } from '@/services/error'
import type { Options, SetStudyRoutineData, StudyRoutineResponse } from '@repo/api-types'
import {
  ensureStudyWeekQueryKey,
  getStudyRoutineQueryKey,
  setStudyRoutineMutation,
} from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useSetStudyRoutine() {
  const queryClient = useQueryClient()

  return useMutation<StudyRoutineResponse, ApiError, Options<SetStudyRoutineData>>({
    ...setStudyRoutineMutation(),
    onSuccess: (routine) => {
      queryClient.setQueryData(getStudyRoutineQueryKey(), routine)
      return queryClient.invalidateQueries({ queryKey: ensureStudyWeekQueryKey() })
    },
  })
}
