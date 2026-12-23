import type { TutorEventTutorProposal, TutorSource, TutorTurnResponse } from '@repo/api-types'
import { getRadarQueryKey } from '@repo/api-types/react-query'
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
  const [proposals, setProposals] = useState<TutorEventTutorProposal[]>([])

  useEffect(() => () => controllerRef.current?.abort(), [])

  const askTutor = useMutation({
    mutationFn: (message: string) => {
      const controller = new AbortController()
      controllerRef.current = controller
      setPartialReply('')
      setPartialSources([])
      setProposals([])
      return streamTutorReply({
        ask,
        message,
        signal: controller.signal,
        onText: (text) => setPartialReply((reply) => reply + text),
        onSource: (source) => setPartialSources((sources) => [...sources, source]),
        onProposal: (proposal) => setProposals((current) => [...current, proposal]),
      })
    },
    onSuccess: async (outcome) => {
      if (outcome.status !== 'done') return

      await queryClient.cancelQueries({ queryKey: turnsQueryKey })
      queryClient.setQueryData<TutorTurnResponse[]>(turnsQueryKey, (turns = []) => [
        ...turns,
        outcome.turn,
      ])
      if (outcome.turn.sources.includes('Radar')) {
        await queryClient.invalidateQueries({ queryKey: getRadarQueryKey() })
      }
    },
  })

  return {
    askTutor,
    partialReply,
    partialSources,
    proposals,
    dismissProposal: (dismissed: TutorEventTutorProposal) =>
      setProposals((current) => current.filter((proposal) => proposal !== dismissed)),
    startOver: () => {
      controllerRef.current?.abort()
      askTutor.reset()
      setProposals([])
    },
    stop: () => controllerRef.current?.abort(),
  }
}
