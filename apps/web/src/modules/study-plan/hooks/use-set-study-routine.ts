import { getStudyRoutineOptions, setStudyRoutineMutation } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { refreshStudyPlan } from '../utils/refresh-study-plan'

export function useSetStudyRoutine() {
  const queryClient = useQueryClient()

  return useMutation({
    ...setStudyRoutineMutation(),
    onSuccess: (routine) => {
      queryClient.setQueryData(getStudyRoutineOptions().queryKey, routine)
      return refreshStudyPlan(queryClient)
    },
  })
}
