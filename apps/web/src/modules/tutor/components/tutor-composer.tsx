import { zodResolver } from '@hookform/resolvers/zod'
import type { AskTutorRequest } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { ArrowUp, Square } from '@repo/ui/components/icons'
import { Label } from '@repo/ui/components/label'
import { Textarea } from '@repo/ui/components/textarea'
import { type KeyboardEvent, type RefObject, useEffect, useRef } from 'react'
import { useForm } from 'react-hook-form'
import type { TutorConversation } from '../hooks/use-ask-tutor'
import { askTutorSchema, maxMessageLength } from '../schemas/tutor.schema'

interface TutorComposerProps {
  conversation: Pick<TutorConversation, 'askTutor' | 'stop'>
  panelRef: RefObject<HTMLElement | null>
  isPage: boolean
  isWelcoming: boolean
  onAsk: (message: string) => void
}

const canHover = () => window.matchMedia('(hover: hover)').matches

export function TutorComposer({
  conversation,
  panelRef,
  isPage,
  isWelcoming,
  onAsk,
}: TutorComposerProps) {
  const {
    register,
    handleSubmit,
    reset,
    setFocus,
    setValue,
    formState: { errors },
  } = useForm<AskTutorRequest>({
    resolver: zodResolver(askTutorSchema),
    defaultValues: { message: '' },
  })
  const stopRef = useRef<HTMLButtonElement>(null)
  const { isPending, data: outcome, variables: lastMessage } = conversation.askTutor

  useEffect(() => {
    if (!isPage) return
    if (canHover()) setFocus('message')
    else if (isWelcoming) panelRef.current?.focus({ preventScroll: true })
  }, [isPage, isWelcoming, panelRef, setFocus])

  useEffect(() => {
    if (isPending) {
      stopRef.current?.focus()
      return
    }
    if (outcome && outcome.status !== 'done') setValue('message', lastMessage)

    const lostFocus = document.activeElement?.contains(panelRef.current)
    if (!outcome || !lostFocus) return
    if (outcome.status !== 'done' || (isPage && canHover())) setFocus('message')
    else panelRef.current?.focus({ preventScroll: true })
  }, [isPending, outcome, lastMessage, isPage, panelRef, setFocus, setValue])

  function send({ message }: AskTutorRequest) {
    reset({ message: '' })
    onAsk(message)
  }

  function sendWithEnter(event: KeyboardEvent<HTMLTextAreaElement>) {
    if (event.key !== 'Enter' || event.shiftKey || event.nativeEvent.isComposing) return
    event.preventDefault()
    event.currentTarget.form?.requestSubmit()
  }

  return (
    <div className="space-y-2">
      <form
        noValidate
        onSubmit={handleSubmit(send)}
        className="flex items-end gap-2 rounded-2xl border border-input bg-card p-2 pl-4 shadow-card outline-primary transition-colors has-[textarea:focus-visible]:border-primary has-[textarea:focus-visible]:outline-1"
      >
        <Label htmlFor="tutor-message" className="sr-only">
          Sua dúvida
        </Label>
        <Textarea
          id="tutor-message"
          rows={1}
          autoComplete="off"
          placeholder="Escreva sua dúvida"
          maxLength={maxMessageLength}
          disabled={isPending}
          aria-invalid={!!errors.message}
          aria-describedby={errors.message && 'tutor-message-error'}
          onKeyDown={sendWithEnter}
          className="max-h-48 min-h-10 resize-none border-0 bg-transparent px-0 py-2 outline-none pointer-coarse:min-h-11"
          {...register('message')}
        />
        {isPending ? (
          <Button
            key="stop"
            ref={stopRef}
            type="button"
            variant="outline"
            size="icon"
            aria-label="Parar"
            className="shrink-0 rounded-t-full"
            onClick={conversation.stop}
          >
            <Square aria-hidden="true" className="size-3.5 fill-current" />
          </Button>
        ) : (
          <Button
            key="send"
            type="submit"
            size="icon"
            aria-label="Enviar"
            className="shrink-0 rounded-t-full"
          >
            <ArrowUp aria-hidden="true" className="size-[18px]" />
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
