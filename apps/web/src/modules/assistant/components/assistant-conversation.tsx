import { TutorChat } from '@/modules/tutor/components/tutor-chat'
import { TutorLoadError } from '@/modules/tutor/components/tutor-load-error'
import { useAskTutor } from '@/modules/tutor/hooks/use-ask-tutor'
import { askAssistant } from '@repo/api-types'
import { getAssistantTurnsOptions } from '@repo/api-types/react-query'
import { Button } from '@repo/ui/components/button'
import { SquarePen } from '@repo/ui/components/icons'
import { useQuery } from '@tanstack/react-query'
import type { RefObject } from 'react'
import { useClearAssistantTurns } from '../hooks/use-clear-assistant-turns'

interface AssistantConversationProps {
  panelRef: RefObject<HTMLDivElement | null>
  onFollowSource: () => void
}

const suggestions = ['O que estudo hoje?', 'Onde estou pior?', 'Explique um erro meu']

export function AssistantConversation({ panelRef, onFollowSource }: AssistantConversationProps) {
  const turnsOptions = getAssistantTurnsOptions()
  const { data: turns, isError, refetch } = useQuery(turnsOptions)
  const conversation = useAskTutor({ turnsQueryKey: turnsOptions.queryKey, ask: askAssistant })
  const clearTurns = useClearAssistantTurns()

  function startOver() {
    clearTurns.mutate(
      {},
      {
        onSuccess: () => {
          conversation.askTutor.reset()
          panelRef.current?.focus()
        },
      },
    )
  }

  if (isError && !turns) {
    return <TutorLoadError message="Não deu para abrir a conversa." onRetry={() => refetch()} />
  }

  if (!turns) return null

  return (
    <>
      {turns.length > 0 && (
        <Button
          variant="ghost"
          size="sm"
          className="-ml-3 self-start text-muted-foreground"
          disabled={conversation.askTutor.isPending || clearTurns.isPending}
          onClick={startOver}
        >
          <SquarePen aria-hidden="true" className="size-4" />
          Nova conversa
        </Button>
      )}
      {clearTurns.isError && (
        <p role="alert" className="text-sm text-destructive">
          Não deu para começar outra conversa. Tente de novo em instantes.
        </p>
      )}
      <TutorChat
        turns={turns}
        conversation={conversation}
        suggestions={suggestions}
        panelRef={panelRef}
        onFollowSource={onFollowSource}
      />
    </>
  )
}
