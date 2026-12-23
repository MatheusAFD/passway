import { useAskTutor } from '@/modules/tutor/hooks/use-ask-tutor'
import { askAssistant } from '@repo/api-types'
import { getAssistantTurnsQueryKey } from '@repo/api-types/react-query'
import type { ReactNode } from 'react'
import { AssistantContext } from '../hooks/use-assistant'

interface AssistantProviderProps {
  children: ReactNode
}

export function AssistantProvider({ children }: AssistantProviderProps) {
  const conversation = useAskTutor({
    turnsQueryKey: getAssistantTurnsQueryKey(),
    ask: askAssistant,
  })

  return <AssistantContext.Provider value={conversation}>{children}</AssistantContext.Provider>
}
