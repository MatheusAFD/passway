import type { ReactNode } from 'react'
import { ConversationList } from './conversation-list'

interface AssistantLayoutProps {
  children: ReactNode
}

export function AssistantLayout({ children }: AssistantLayoutProps) {
  return (
    <div className="flex h-[calc(100dvh-10.75rem-env(safe-area-inset-bottom))] gap-8 lg:-mb-8 lg:h-[calc(100dvh-4rem)]">
      <div className="mx-auto flex min-w-0 max-w-3xl flex-1 flex-col gap-4">{children}</div>
      <ConversationList />
    </div>
  )
}
