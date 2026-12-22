import type { MockExamResponse, StartMockExamRequest } from '@repo/api-types'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { mockExamService } from '.'
import { practiceProgressQueryKey } from '../practice/use-practice-service'
import { studyWeekQueryKey } from '../study-plan/use-study-plan-service'
import type { SetChoiceParams } from './mock-exam-service'

export const mockExamOptionsQueryKey = 'mock-exam-options' as const
export const mockExamQueryKey = 'mock-exam' as const
export const mockExamResultQueryKey = 'mock-exam-result' as const

export function useMockExamOptions({ enabled = true }: { enabled?: boolean } = {}) {
  return useQuery({
    enabled,
    queryKey: [mockExamOptionsQueryKey],
    queryFn: async () => {
      const [error, result] = await mockExamService.getOptions()
      if (error || !result) throw error || new Error('Failed to fetch mock exam options')
      return result
    },
  })
}

export function useStartMockExam() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (data: StartMockExamRequest) => {
      const [error, result] = await mockExamService.start(data)
      if (error || !result) throw error || new Error('Failed to start mock exam')
      return result
    },
    // Also after a failure: starting is refused when another tab has already started one.
    onSettled: () => queryClient.invalidateQueries({ queryKey: [mockExamOptionsQueryKey] }),
  })
}

export function useMockExam(id: string) {
  return useQuery({
    queryKey: [mockExamQueryKey, id],
    queryFn: async () => {
      const [error, result] = await mockExamService.get(id)
      if (error || !result) throw error || new Error('Failed to fetch mock exam')
      return result
    },
  })
}

export function useSetMockExamChoice(id: string) {
  const queryClient = useQueryClient()
  const queryKey = [mockExamQueryKey, id]

  return useMutation({
    // Runs one at a time, so the last choice is the one that stays, and the submission waits for it.
    scope: { id: getScope(id) },
    // Fails at once when offline, instead of waiting silently for the connection.
    networkMode: 'always',
    mutationFn: async (params: Omit<SetChoiceParams, 'id'>) => {
      const [error] = await mockExamService.setChoice({ id, ...params })
      if (error) throw error
    },
    onSuccess: async (_, { position, choice }) => {
      await queryClient.cancelQueries({ queryKey })
      queryClient.setQueryData<MockExamResponse>(
        queryKey,
        (mockExam) =>
          mockExam && {
            ...mockExam,
            questions: mockExam.questions.map((question) =>
              question.position === position ? { ...question, choice } : question,
            ),
          },
        // The time left counts from when the server answered, and this is not a new answer.
        { updatedAt: queryClient.getQueryState(queryKey)?.dataUpdatedAt },
      )
    },
  })
}

export function useSubmitMockExam(id: string) {
  const queryClient = useQueryClient()

  return useMutation({
    scope: { id: getScope(id) },
    networkMode: 'always',
    mutationFn: async () => {
      const [error] = await mockExamService.submit(id)
      if (error) throw error
    },
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: [mockExamOptionsQueryKey] }),
        queryClient.invalidateQueries({ queryKey: [practiceProgressQueryKey] }),
        queryClient.invalidateQueries({ queryKey: [studyWeekQueryKey] }),
      ]),
  })
}

export function useDiscardMockExam(id: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async () => {
      const [error] = await mockExamService.discard(id)
      if (error) throw error
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: [mockExamOptionsQueryKey] }),
  })
}

export function useMockExamResult(id: string) {
  return useQuery({
    queryKey: [mockExamResultQueryKey, id],
    queryFn: async () => {
      const [error, result] = await mockExamService.getResult(id)
      if (error || !result) throw error || new Error('Failed to fetch mock exam result')
      return result
    },
  })
}

function getScope(id: string): string {
  return `${mockExamQueryKey}-${id}`
}
