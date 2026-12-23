import { TutorLoadError } from '@/modules/tutor/components/tutor-load-error'
import { TutorTurn } from '@/modules/tutor/components/tutor-turn'
import { getAssistantConversationOptions } from '@repo/api-types/react-query'
import { Skeleton } from '@repo/ui/components/skeleton'
import { useQuery } from '@tanstack/react-query'
import { BackButton } from './back-button'

interface EarlierConversationProps {
  id: string
  onBack: () => void
  onFollowSource: () => void
}

export function EarlierConversation({ id, onBack, onFollowSource }: EarlierConversationProps) {
  const {
    data: turns,
    isPending,
    refetch,
  } = useQuery(getAssistantConversationOptions({ path: { id } }))

  return (
    <div className="flex min-h-0 flex-1 flex-col gap-4">
      <BackButton onClick={onBack}>Conversas anteriores</BackButton>
      {isPending && <Skeleton className="h-32" />}
      {!isPending && !turns && (
        <TutorLoadError message="Não deu para abrir esta conversa." onRetry={() => refetch()} />
      )}
      <div className="min-h-0 flex-1 space-y-6 overflow-y-auto">
        {turns?.map((turn) => (
          <TutorTurn
            key={turn.id}
            message={turn.message}
            reply={turn.reply}
            sources={turn.sources}
            onFollowSource={onFollowSource}
          />
        ))}
      </div>
    </div>
  )
}
