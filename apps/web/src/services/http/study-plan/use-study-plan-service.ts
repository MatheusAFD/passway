import type { SetStudyRoutineRequest } from '@repo/api-types'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { studyPlanService } from '.'
import type { SetSessionCompletedParams } from './study-plan-service'

export const studyRoutineQueryKey = 'study-routine' as const
export const studyWeekQueryKey = 'study-week' as const

export function useStudyRoutine() {
  return useQuery({
    queryKey: [studyRoutineQueryKey],
    queryFn: async () => {
      const [error, result] = await studyPlanService.getRoutine()
      if (error || !result) throw error || new Error('Failed to fetch study routine')
      return result
    },
  })
}

export function useSetStudyRoutine() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (data: SetStudyRoutineRequest) => {
      const [error, result] = await studyPlanService.setRoutine(data)
      if (error || !result) throw error || new Error('Failed to save study routine')
      return result
    },
    onSuccess: (routine) => {
      queryClient.setQueryData([studyRoutineQueryKey], routine)
      return queryClient.invalidateQueries({ queryKey: [studyWeekQueryKey] })
    },
  })
}

export function useStudyWeek({ enabled = true }: { enabled?: boolean } = {}) {
  return useQuery({
    enabled,
    queryKey: [studyWeekQueryKey],
    // Repeating this PUT returns the same week, so it is safe to refetch like a GET.
    queryFn: async () => {
      const [error, result] = await studyPlanService.ensureWeek()
      if (error || !result) throw error || new Error('Failed to fetch study week')
      return result
    },
  })
}

export function useSetSessionCompleted() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (params: SetSessionCompletedParams) => {
      const [error] = await studyPlanService.setSessionCompleted(params)
      if (error) throw error
    },
    // Also after a failure: a session is refused when its week is over.
    onSettled: () => queryClient.invalidateQueries({ queryKey: [studyWeekQueryKey] }),
  })
}
