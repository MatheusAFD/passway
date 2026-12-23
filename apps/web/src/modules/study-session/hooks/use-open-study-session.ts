import { useNavigate } from '@tanstack/react-router'
import { useStartStudySession } from './use-start-study-session'

interface UseOpenStudySessionParams {
  onOpen?: () => void
}

export function useOpenStudySession({ onOpen }: UseOpenStudySessionParams = {}) {
  const navigate = useNavigate()
  const startSession = useStartStudySession()

  return {
    isOpening: startSession.isPending,
    isError: startSession.isError,
    openSession: (id: string) =>
      startSession.mutate(
        { path: { id } },
        {
          onSuccess: () => {
            onOpen?.()
            return navigate({ to: '/study-plan/sessions/$id', params: { id } })
          },
        },
      ),
  }
}
