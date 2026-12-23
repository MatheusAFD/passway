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
    studyExtra: (body: CreateStudySessionRequest) => {
      const created = createSession.data
      const wanted = createSession.variables?.body
      if (created && wanted?.minutes === body.minutes && wanted.topicSlug === body.topicSlug) {
        openSession(created.id)
        return
      }
      createSession.mutate({ body }, { onSuccess: ({ id }) => openSession(id) })
    },
  }
}
