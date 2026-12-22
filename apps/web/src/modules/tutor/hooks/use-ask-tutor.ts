import { getTutorTurnsOptions } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { streamTutorReply } from '../utils/stream-tutor-reply'

export function useAskTutor(questionId: string) {
  const queryClient = useQueryClient()
  const controllerRef = useRef<AbortController>(null)
  const [partialReply, setPartialReply] = useState('')

  useEffect(() => () => controllerRef.current?.abort(), [])

  const askTutor = useMutation({
    mutationFn: (message: string) => {
      const controller = new AbortController()
      controllerRef.current = controller
      setPartialReply('')
      return streamTutorReply({
        questionId,
        message,
        signal: controller.signal,
        onText: (text) => setPartialReply((reply) => reply + text),
      })
    },
    onSuccess: async (outcome) => {
      if (outcome.status !== 'done') return

      const { queryKey } = getTutorTurnsOptions({ path: { id: questionId } })
      await queryClient.cancelQueries({ queryKey })
      queryClient.setQueryData(queryKey, (turns = []) => [...turns, outcome.turn])
    },
  })

  return { askTutor, partialReply, stop: () => controllerRef.current?.abort() }
}
