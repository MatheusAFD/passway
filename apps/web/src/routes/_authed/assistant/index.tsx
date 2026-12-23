import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { AssistantConversation } from '@/modules/assistant/components/assistant-conversation'
import { AssistantLayout } from '@/modules/assistant/components/assistant-layout'
import { getAssistantTurnsOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/assistant/')({ component: AssistantPage })

function AssistantPage() {
  const { data: turns, isPending } = useQuery(getAssistantTurnsOptions())

  if (isPending) return <PageLoading />
  if (!turns) return <PageError />

  return (
    <AssistantLayout>
      <AssistantConversation turns={turns} />
    </AssistantLayout>
  )
}
