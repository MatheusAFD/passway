import { formatShortDate } from '@/common/utils/format'
import { TutorLoadError } from '@/modules/tutor/components/tutor-load-error'
import { listAssistantConversationsOptions } from '@repo/api-types/react-query'
import { Button } from '@repo/ui/components/button'
import { Skeleton } from '@repo/ui/components/skeleton'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { BackButton } from './back-button'
import { EarlierConversation } from './earlier-conversation'

interface EarlierConversationsProps {
  onBack: () => void
  onFollowSource: () => void
}

export function EarlierConversations({ onBack, onFollowSource }: EarlierConversationsProps) {
  const [openId, setOpenId] = useState<string>()
  const {
    data: conversations,
    isPending,
    refetch,
  } = useQuery({ ...listAssistantConversationsOptions(), staleTime: 0 })

  if (openId) {
    return (
      <EarlierConversation
        id={openId}
        onBack={() => setOpenId(undefined)}
        onFollowSource={onFollowSource}
      />
    )
  }

  return (
    <div className="flex min-h-0 flex-1 flex-col gap-3">
      <BackButton onClick={onBack}>Conversa atual</BackButton>
      <h3 className="font-semibold">Conversas anteriores</h3>
      {isPending && <Skeleton className="h-32" />}
      {!isPending && !conversations && (
        <TutorLoadError
          message="Não deu para abrir as conversas anteriores."
          onRetry={() => refetch()}
        />
      )}
      {conversations?.length === 0 && (
        <p className="text-sm text-muted-foreground">
          Ainda não há nenhuma. Elas aparecem aqui quando você começa uma nova conversa.
        </p>
      )}
      <ul className="-mx-2 min-h-0 flex-1 overflow-y-auto">
        {conversations?.map(({ id, opening, messageCount, lastAskedAt }) => (
          <li key={id}>
            <Button
              variant="bare"
              size="bare"
              onClick={() => setOpenId(id)}
              className="block w-full space-y-0.5 rounded-lg px-2 py-2.5 text-left text-sm -outline-offset-2 hover:bg-muted"
            >
              <span className="line-clamp-2 font-medium break-words">{opening}</span>
              <span className="block text-xs text-muted-foreground tabular-nums">
                {`${formatShortDate(lastAskedAt)} · ${messageCount} ${messageCount === 1 ? 'mensagem' : 'mensagens'}`}
              </span>
            </Button>
          </li>
        ))}
      </ul>
    </div>
  )
}
