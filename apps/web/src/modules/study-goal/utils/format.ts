import type { StudyGoalImpactResponse } from '@repo/api-types'

export function formatImpact({ newTopics, sharedTopics }: StudyGoalImpactResponse): string {
  const added = `${newTopics} ${newTopics === 1 ? 'assunto novo' : 'assuntos novos'}`
  if (sharedTopics === 0) return added
  return `${added}, ${sharedTopics} já ${sharedTopics === 1 ? 'está' : 'estão'} no seu plano`
}
