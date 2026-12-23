import { refreshStudyPlan } from '@/modules/study-plan/utils/refresh-study-plan'
import { getStudySessionOptions, startStudySessionMutation } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export function useStartStudySession() {
  const queryClient = useQueryClient()

  return useMutation({
    ...startStudySessionMutation(),
    onSuccess: (session) => {
      queryClient.setQueryData(
        getStudySessionOptions({ path: { id: session.id } }).queryKey,
        session,
      )
      return refreshStudyPlan(queryClient)
    },
  })
}
