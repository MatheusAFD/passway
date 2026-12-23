import { BackLink } from '@/common/components/back-link'
import { TutorTurn } from '@/modules/tutor/components/tutor-turn'
import type { TutorTurnResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { useNewConversation } from '../hooks/use-new-conversation'

interface EarlierConversationProps {
  turns: TutorTurnResponse[]
}

export function EarlierConversation({ turns }: EarlierConversationProps) {
  const { startConversation, isStarting, isError } = useNewConversation()

  return (
    <>
      <div className="space-y-1">
        <BackLink to="/assistant">Conversa atual</BackLink>
        <h1 className="line-clamp-2 text-xl font-semibold tracking-tight">{turns[0]?.message}</h1>
      </div>
      <div
        role="log"
        aria-label="Conversa"
        className="min-h-0 flex-1 space-y-8 overflow-y-auto py-4 pr-1 fade-edges [scrollbar-width:thin]"
      >
        {turns.map((turn) => (
          <TutorTurn
            key={turn.id}
            message={turn.message}
            reply={turn.reply}
            sources={turn.sources}
          />
        ))}
      </div>
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border bg-card py-2.5 pr-2.5 pl-4 text-sm shadow-card">
        <p
          className={isError ? 'text-destructive' : 'text-muted-foreground'}
          role={isError ? 'alert' : undefined}
        >
          {isError
            ? 'Não deu para começar outra conversa. Tente de novo em instantes.'
            : 'Esta conversa já terminou.'}
        </p>
        <Button size="sm" disabled={isStarting} onClick={() => startConversation()}>
          Nova conversa
        </Button>
      </div>
    </>
  )
}
