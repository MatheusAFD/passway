import { TutorChat } from '@/modules/tutor/components/tutor-chat'
import { TutorMark } from '@/modules/tutor/components/tutor-mark'
import type { TutorTurnResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { SquarePen } from '@repo/ui/components/icons'
import { AnimatePresence } from 'motion/react'
import * as m from 'motion/react-m'
import { useRef } from 'react'
import { useAssistant } from '../hooks/use-assistant'
import { useNewConversation } from '../hooks/use-new-conversation'
import { formatGreeting } from '../utils/format'
import { suggestions } from '../utils/suggestions'
import { AssistantProposal } from './assistant-proposal'

interface AssistantConversationProps {
  turns: TutorTurnResponse[]
}

export function AssistantConversation({ turns }: AssistantConversationProps) {
  const panelRef = useRef<HTMLElement>(null)
  const conversation = useAssistant()
  const { startConversation, isStarting, isError } = useNewConversation()
  const isEmpty = turns.length === 0 && !conversation.askTutor.isPending

  return (
    <section
      ref={panelRef}
      tabIndex={-1}
      aria-label="Assistente"
      className="flex min-h-0 flex-1 flex-col gap-3 outline-none"
    >
      {!isEmpty && (
        <header className="flex items-center justify-between gap-4">
          <h1 className="flex items-center gap-2.5 font-semibold">
            <TutorMark isThinking={conversation.askTutor.isPending} className="text-primary" />
            Assistente
          </h1>
          <Button
            variant="ghost"
            size="sm"
            className="text-muted-foreground"
            disabled={isStarting}
            onClick={() => startConversation()}
          >
            <SquarePen aria-hidden="true" className="size-4" />
            Nova conversa
          </Button>
        </header>
      )}
      {isError && (
        <p role="alert" className="text-sm text-destructive">
          Não deu para começar outra conversa. Tente de novo em instantes.
        </p>
      )}
      <TutorChat
        turns={turns}
        conversation={conversation}
        suggestions={isEmpty ? suggestions : []}
        panelRef={panelRef}
        isPage
        welcome={
          <div className="flex flex-col items-center gap-5 pb-2 text-center">
            <TutorMark className="size-14 text-primary" />
            <h1 className="text-[1.75rem] leading-tight font-semibold tracking-tight lg:text-[2.25rem]">
              <span className="inline-block">{`${formatGreeting(new Date())}.`}</span>{' '}
              <span className="inline-block">O que vamos ver?</span>
            </h1>
          </div>
        }
        afterTurns={
          <AnimatePresence initial={false}>
            {conversation.proposals.map((proposal) => (
              <m.div
                key={JSON.stringify(proposal)}
                initial={{ opacity: 0, y: 12 }}
                animate={{ opacity: 1, y: 0 }}
                exit={{ opacity: 0, scale: 0.96 }}
                transition={{ duration: 0.2 }}
              >
                <AssistantProposal
                  proposal={proposal}
                  onDismiss={() => conversation.dismissProposal(proposal)}
                />
              </m.div>
            ))}
          </AnimatePresence>
        }
      />
      <p className="text-center text-xs text-muted-foreground">
        Feito por IA, sem fonte conferida. Pode errar.
      </p>
    </section>
  )
}
