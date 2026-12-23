import { formatMoment } from '@/common/utils/format'
import {
  getAssistantTurnsOptions,
  listAssistantConversationsOptions,
} from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'

const linkClassName =
  'block rounded-xl px-3 py-2 text-sm transition-colors hover:bg-muted aria-[current=page]:bg-accent'

export function ConversationList() {
  const { data: turns } = useQuery(getAssistantTurnsOptions())
  const { data: conversations = [] } = useQuery({
    ...listAssistantConversationsOptions(),
    staleTime: 0,
  })
  const now = new Date()
  const opening = turns?.[0]?.message

  if (conversations.length === 0) return null

  return (
    <nav
      aria-label="Conversas"
      className="w-60 shrink-0 space-y-1 overflow-y-auto border-l pl-4 [scrollbar-width:thin] max-xl:hidden"
    >
      <Link to="/assistant" activeOptions={{ exact: true }} className={linkClassName}>
        <span className="block truncate font-medium">{opening ?? 'Nova conversa'}</span>{' '}
        <span className="text-xs text-muted-foreground">Agora</span>
      </Link>
      <h2 className="px-3 pt-4 pb-1 text-xs text-muted-foreground">Anteriores</h2>
      {conversations.map(({ id, opening: title, lastAskedAt }) => (
        <Link key={id} to="/assistant/$id" params={{ id }} className={linkClassName}>
          <span className="block truncate">{title}</span>{' '}
          <span className="text-xs text-muted-foreground tabular-nums">
            {formatMoment(lastAskedAt, now)}
          </span>
        </Link>
      ))}
    </nav>
  )
}
