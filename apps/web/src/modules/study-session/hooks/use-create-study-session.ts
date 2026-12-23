import { refreshStudyPlan } from '@/modules/study-plan/utils/refresh-study-plan'
import { createStudySessionMutation, getStudySessionOptions } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useCreateStudySession() {
  const queryClient = useQueryClient()

  return useMutation({
    ...createStudySessionMutation(),
    onSuccess: (session) => {
      queryClient.setQueryData(
        getStudySessionOptions({ path: { id: session.id } }).queryKey,
        session,
      )
      return refreshStudyPlan(queryClient)
    },
  })
}
