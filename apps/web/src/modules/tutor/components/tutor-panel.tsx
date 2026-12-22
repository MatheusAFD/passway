import { zodResolver } from '@hookform/resolvers/zod'
import type { AskTutorRequest } from '@repo/api-types'
import { getTutorTurnsOptions } from '@repo/api-types/react-query'
import { Button } from '@repo/ui/components/button'
import { Input } from '@repo/ui/components/input'
import { Label } from '@repo/ui/components/label'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef } from 'react'
import { useForm } from 'react-hook-form'
import { useAskTutor } from '../hooks/use-ask-tutor'
import { askTutorSchema, maxMessageLength } from '../schemas/tutor.schema'
import { TutorTurn } from './tutor-turn'

interface TutorPanelProps {
  questionId: string
  isCorrect: boolean
}

export function TutorPanel({ questionId, isCorrect }: TutorPanelProps) {
  const {
    data: turns,
    isError,
    refetch,
  } = useQuery(getTutorTurnsOptions({ path: { id: questionId } }))
  const { askTutor, partialReply, stop } = useAskTutor(questionId)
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
  const panelRef = useRef<HTMLElement>(null)
  const stopRef = useRef<HTMLButtonElement>(null)
  const { isPending, data: outcome } = askTutor
  const suggestions = [
    isCorrect ? 'Por que está certo?' : 'Por que errei?',
    'Explique o conceito',
    'Dê um exemplo',
  ]

  useEffect(() => {
    panelRef.current?.focus()
  }, [])

  useEffect(() => {
    if (isPending) {
      stopRef.current?.focus()
      return
    }

    const lostFocus = document.activeElement === document.body
    if (!outcome || !lostFocus) return
    if (outcome.status === 'done') panelRef.current?.focus({ preventScroll: true })
    else setFocus('message')
  }, [isPending, outcome, setFocus])

  async function ask({ message }: AskTutorRequest) {
    reset()
    const { status } = await askTutor.mutateAsync(message)
    if (status !== 'done') reset({ message })
  }

  return (
    <section
      ref={panelRef}
      tabIndex={-1}
      aria-labelledby="tutor-title"
      className="space-y-4 border-t pt-4 outline-none"
    >
      <div>
        <h2 id="tutor-title" className="font-semibold">
          Tirar dúvida
        </h2>
        <p className="text-sm text-muted-foreground">
          Explicação feita por IA, sem fonte conferida. Pode errar.
        </p>
      </div>

      {isError && (
        <div role="alert" className="space-y-2 text-sm">
          <p className="text-destructive">Não deu para abrir a conversa desta questão.</p>
          <Button variant="outline" size="sm" onClick={() => refetch()}>
            Tentar de novo
          </Button>
        </div>
      )}

      {turns && (
        <>
          <div role="log" aria-label="Conversa" aria-busy={isPending} className="space-y-4">
            {turns.map((turn) => (
              <TutorTurn key={turn.id} message={turn.message} reply={turn.reply} />
            ))}
            {isPending && <TutorTurn message={askTutor.variables} reply={partialReply} />}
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
        </>
      )}
    </section>
  )
}
