import type { TutorConversation } from '@/modules/tutor/hooks/use-ask-tutor'
import { createContext, useContext } from 'react'

export const AssistantContext = createContext<TutorConversation | null>(null)

export function useAssistant() {
  const conversation = useContext(AssistantContext)
  if (!conversation) throw new Error('useAssistant must be used inside AssistantProvider')
  return conversation
}
