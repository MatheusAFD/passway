import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { AssistantLayout } from '@/modules/assistant/components/assistant-layout'
import { EarlierConversation } from '@/modules/assistant/components/earlier-conversation'
import { getAssistantConversationOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/assistant/$id')({
  component: EarlierConversationPage,
})

function EarlierConversationPage() {
  const { id } = Route.useParams()
  const { data: turns, isPending } = useQuery(getAssistantConversationOptions({ path: { id } }))

  if (isPending) return <PageLoading />
  if (!turns) return <PageError />

  return (
    <AssistantLayout>
      <EarlierConversation key={id} turns={turns} />
    </AssistantLayout>
  )
}
