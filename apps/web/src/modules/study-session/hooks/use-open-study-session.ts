import { useNavigate } from '@tanstack/react-router'
import { useStartStudySession } from './use-start-study-session'

export function useOpenStudySession() {
  const navigate = useNavigate()
  const startSession = useStartStudySession()

  return {
    isOpening: startSession.isPending,
    isError: startSession.isError,
    openSession: (id: string) =>
      startSession.mutate(
        { path: { id } },
        {
          onSuccess: () => navigate({ to: '/study-plan/sessions/$id', params: { id } }),
        },
      ),
  }
}
