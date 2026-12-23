import type { CreateStudySessionRequest } from '@repo/api-types'
import { useCreateStudySession } from './use-create-study-session'
import { useOpenStudySession } from './use-open-study-session'

interface UseStudyExtraParams {
  onOpen?: () => void
}

export function useStudyExtra({ onOpen }: UseStudyExtraParams = {}) {
  const createSession = useCreateStudySession()
  const { openSession, isOpening, isError } = useOpenStudySession({ onOpen })

  return {
    isPending: createSession.isPending || isOpening,
    isError: createSession.isError || isError,
    studyExtra: (body: CreateStudySessionRequest) =>
      createSession.mutate({ body }, { onSuccess: ({ id }) => openSession(id) }),
  }
}
