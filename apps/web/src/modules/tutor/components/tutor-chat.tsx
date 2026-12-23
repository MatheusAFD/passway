import type { TutorTurnResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { cn } from '@repo/ui/lib/utils'
import type { ReactNode, RefObject } from 'react'
import type { TutorConversation } from '../hooks/use-ask-tutor'
import { useFollowEnd } from '../hooks/use-follow-end'
import { TutorComposer } from './tutor-composer'
import { TutorTurn } from './tutor-turn'

interface TutorChatProps {
  turns: TutorTurnResponse[]
  conversation: TutorConversation
  suggestions: string[]
  panelRef: RefObject<HTMLElement | null>
  isPage?: boolean
  welcome?: ReactNode
  afterTurns?: ReactNode
}

export function TutorChat({
  turns,
  conversation,
  suggestions,
  panelRef,
  isPage = false,
  welcome,
  afterTurns,
}: TutorChatProps) {
  const { askTutor, partialReply, partialSources } = conversation
  const { ref: logRef, scrollToEnd } = useFollowEnd()
  const { isPending, data: outcome } = askTutor
  const isWelcoming = !!welcome && turns.length === 0 && !isPending

  function ask(message: string) {
    scrollToEnd()
    askTutor.mutate(message)
  }

  return (
    <div
      className={cn(
        'flex min-h-0 flex-1 flex-col gap-4',
        !isPage && 'text-sm',
        isWelcoming && 'justify-center',
      )}
    >
      {isWelcoming && welcome}
      <div
        ref={logRef}
        role="log"
        aria-label="Conversa"
        aria-busy={isPending}
        className={cn(
          'min-h-0 overflow-y-auto [scrollbar-width:thin]',
          isPage ? 'space-y-8 pr-1' : 'space-y-6',
          !isWelcoming && ['flex-1', isPage && 'fade-edges py-4'],
        )}
      >
        {turns.map((turn) => (
          <TutorTurn
            key={turn.id}
            message={turn.message}
            reply={turn.reply}
            sources={turn.sources}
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

      {suggestions.length > 0 && (
        <div className={cn('flex flex-wrap gap-2', isWelcoming && 'order-last justify-center')}>
          {suggestions.map((message) => (
            <Button
              key={message}
              variant="outline"
              size="sm"
              disabled={isPending}
              onClick={() => ask(message)}
            >
              {message}
            </Button>
          ))}
        </div>
      )}

      <TutorComposer
        conversation={conversation}
        panelRef={panelRef}
        isPage={isPage}
        isWelcoming={isWelcoming}
        onAsk={ask}
      />
    </div>
  )
}
