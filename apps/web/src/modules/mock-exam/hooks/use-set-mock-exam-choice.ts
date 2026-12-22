import { type MockExamResponse, clearMockExamChoice, setMockExamChoice } from '@repo/api-types'
import { getMockExamQueryKey } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { getSaveQueue } from '../utils/save-queue'

type SetMockExamChoiceParams = {
  position: number
  choice: string | null
}

export function useSetMockExamChoice(id: string) {
  const queryClient = useQueryClient()
  const queryKey = getMockExamQueryKey({ path: { id } })

  return useMutation({
    ...getSaveQueue(id),
    mutationFn: ({ position, choice }: SetMockExamChoiceParams) => {
      const request = { path: { id, position }, throwOnError: true } as const
      return choice === null
        ? clearMockExamChoice(request)
        : setMockExamChoice({ ...request, body: { choice } })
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
