import type { TutorSource, TutorTurnResponse } from '@repo/api-types'
import { type QueryKey, useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { type AskForReply, streamTutorReply } from '../utils/stream-tutor-reply'

interface UseAskTutorParams {
  turnsQueryKey: QueryKey
  ask: AskForReply
}

export type TutorConversation = ReturnType<typeof useAskTutor>

export function useAskTutor({ turnsQueryKey, ask }: UseAskTutorParams) {
  const queryClient = useQueryClient()
  const controllerRef = useRef<AbortController>(null)
  const [partialReply, setPartialReply] = useState('')
  const [partialSources, setPartialSources] = useState<TutorSource[]>([])

  useEffect(() => () => controllerRef.current?.abort(), [])

  const askTutor = useMutation({
    mutationFn: (message: string) => {
      const controller = new AbortController()
      controllerRef.current = controller
      setPartialReply('')
      setPartialSources([])
      return streamTutorReply({
        ask,
        message,
        signal: controller.signal,
        onText: (text) => setPartialReply((reply) => reply + text),
        onSource: (source) => setPartialSources((sources) => [...sources, source]),
      })
    },
    onSuccess: async (outcome) => {
      if (outcome.status !== 'done') return

      await queryClient.cancelQueries({ queryKey: turnsQueryKey })
      queryClient.setQueryData<TutorTurnResponse[]>(turnsQueryKey, (turns = []) => [
        ...turns,
        outcome.turn,
      ])
    },
  })

  return { askTutor, partialReply, partialSources, stop: () => controllerRef.current?.abort() }
}
