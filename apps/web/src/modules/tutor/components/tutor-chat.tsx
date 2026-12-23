import { zodResolver } from '@hookform/resolvers/zod'
import type { AskTutorRequest, TutorTurnResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Input } from '@repo/ui/components/input'
import { Label } from '@repo/ui/components/label'
import { type ReactNode, type RefObject, useEffect, useRef } from 'react'
import { useForm } from 'react-hook-form'
import type { TutorConversation } from '../hooks/use-ask-tutor'
import { useFollowEnd } from '../hooks/use-follow-end'
import { askTutorSchema, maxMessageLength } from '../schemas/tutor.schema'
import { TutorTurn } from './tutor-turn'

interface TutorChatProps {
  turns: TutorTurnResponse[]
  conversation: TutorConversation
  suggestions: string[]
  panelRef: RefObject<HTMLElement | null>
  afterTurns?: ReactNode
  onFollowSource?: () => void
}

export function TutorChat({
  turns,
  conversation,
  suggestions,
  panelRef,
  afterTurns,
  onFollowSource,
}: TutorChatProps) {
  const { askTutor, partialReply, partialSources, stop } = conversation
  const {
    register,
    handleSubmit,
    reset,
    setFocus,
    formState: { errors },
  } = useForm<AskTutorRequest>({
    resolver: zodResolver(askTutorSchema),
    defaultValues: { message: '' },
  })
  const { ref: logRef, scrollToEnd } = useFollowEnd()
  const stopRef = useRef<HTMLButtonElement>(null)
  const { isPending, data: outcome } = askTutor

  useEffect(() => {
    if (isPending) {
      stopRef.current?.focus()
      return
    }

    const lostFocus = document.activeElement?.contains(panelRef.current)
    if (!outcome || !lostFocus) return
    if (outcome.status === 'done') panelRef.current?.focus({ preventScroll: true })
    else setFocus('message')
  }, [isPending, outcome, panelRef, setFocus])

  async function ask({ message }: AskTutorRequest) {
    reset()
    scrollToEnd()
    const { status } = await askTutor.mutateAsync(message)
    if (status !== 'done') reset({ message })
  }

  return (
    <div className="flex min-h-0 flex-1 flex-col gap-4">
      <div
        ref={logRef}
        role="log"
        aria-label="Conversa"
        aria-busy={isPending}
        className="min-h-0 flex-1 space-y-6 overflow-y-auto"
      >
        {turns.map((turn) => (
          <TutorTurn
            key={turn.id}
            message={turn.message}
            reply={turn.reply}
            sources={turn.sources}
            onFollowSource={onFollowSource}
          />
        ))}
        {isPending && (
          <TutorTurn
            message={askTutor.variables}
            reply={partialReply}
            sources={partialSources}
            isPending
          />
        )}
        {!isPending && afterTurns}
      </div>

      {outcome?.status === 'failed' && (
        <p role="alert" className="text-sm text-destructive">
          {outcome.reason}
        </p>
      )}

      <div className="flex flex-wrap gap-2">
        {suggestions.map((message) => (
          <Button
            key={message}
            variant="outline"
            size="sm"
            disabled={isPending}
            onClick={() => ask({ message })}
          >
            {message}
          </Button>
        ))}
      </div>

      <form onSubmit={handleSubmit(ask)} className="flex gap-2" noValidate>
        <Label htmlFor="tutor-message" className="sr-only">
          Sua dúvida
        </Label>
        <Input
          id="tutor-message"
          autoComplete="off"
          placeholder="Escreva sua dúvida"
          maxLength={maxMessageLength}
          disabled={isPending}
          aria-invalid={!!errors.message}
          aria-describedby={errors.message && 'tutor-message-error'}
          {...register('message')}
        />
        {isPending ? (
          <Button key="stop" ref={stopRef} type="button" variant="outline" onClick={stop}>
            Parar
          </Button>
        ) : (
          <Button key="send" type="submit">
            Enviar
          </Button>
        )}
      </form>
      {errors.message && (
        <p id="tutor-message-error" className="text-sm text-destructive">
          {errors.message.message}
        </p>
      )}
    </div>
  )
}
