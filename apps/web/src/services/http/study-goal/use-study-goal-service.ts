import type { SetStudyGoalRequest } from '@repo/api-types'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { studyGoalService } from '.'
import { practiceProgressQueryKey } from '../practice/use-practice-service'
import { studyWeekQueryKey } from '../study-plan/use-study-plan-service'

export const studyGoalQueryKey = 'study-goal' as const

export function useStudyGoal() {
  return useQuery({
    queryKey: [studyGoalQueryKey],
    queryFn: async () => {
      const [error, result] = await studyGoalService.get()
      if (error) throw error
      return result
    },
  })
}

export function useSetStudyGoal() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (data: SetStudyGoalRequest) => {
      const [error, result] = await studyGoalService.set(data)
      if (error || !result) throw error || new Error('Failed to save study goal')
      return result
    },
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: [studyGoalQueryKey] }),
        queryClient.invalidateQueries({ queryKey: [practiceProgressQueryKey] }),
        queryClient.invalidateQueries({ queryKey: [studyWeekQueryKey] }),
      ]),
  })
}
