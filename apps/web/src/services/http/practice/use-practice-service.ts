import type { SubmitAnswerRequest } from '@repo/api-types'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { practiceService } from '.'
import { studyWeekQueryKey } from '../study-plan/use-study-plan-service'
import type { NextQuestionParams } from './practice-service'

export const practiceQuestionQueryKey = 'practice-question' as const
export const practiceProgressQueryKey = 'practice-progress' as const

export function useNextQuestion(params: NextQuestionParams) {
  return useQuery({
    queryKey: [practiceQuestionQueryKey, params],
    queryFn: async () => {
      const [error, result] = await practiceService.getNextQuestion(params)
      if (error) throw error
      return result
    },
    // An answered question is no longer the next one, so a background refetch would swap it on screen.
    staleTime: Number.POSITIVE_INFINITY,
    gcTime: 0,
  })
}

export function useSubmitAnswer() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (data: SubmitAnswerRequest) => {
      const [error, result] = await practiceService.submitAnswer(data)
      if (error || !result) throw error || new Error('Failed to submit answer')
      return result
    },
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: [practiceProgressQueryKey] }),
        queryClient.invalidateQueries({ queryKey: [studyWeekQueryKey] }),
      ]),
  })
}

export function usePracticeProgress({ enabled = true }: { enabled?: boolean } = {}) {
  return useQuery({
    enabled,
    queryKey: [practiceProgressQueryKey],
    queryFn: async () => {
      const [error, result] = await practiceService.getProgress()
      if (error || !result) throw error || new Error('Failed to fetch practice progress')
      return result
    },
  })
}
