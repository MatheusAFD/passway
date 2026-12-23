import type { DayOffPreviewResponse } from '@repo/api-types'

interface MovedTopic {
  slug: string
  name: string
  date: string
}

export function describeDayOff(
  { date, now, after, droppedTopics }: DayOffPreviewResponse,
  today: string,
) {
  const droppedSlugs = new Set(droppedTopics.map(({ slug }) => slug))
  const moved = new Map<string, MovedTopic>()
  for (const { topicSlug, topicName, ...session } of now) {
    if (session.date !== date || session.isCompleted || !topicSlug || !topicName) continue
    if (droppedSlugs.has(topicSlug)) continue

    const next = after.find(
      (other) =>
        other.topicSlug === topicSlug &&
        other.date >= today &&
        other.date !== date &&
        !other.isCompleted,
    )
    if (next) moved.set(topicSlug, { slug: topicSlug, name: topicName, date: next.date })
  }
  return { moved: [...moved.values()], dropped: droppedTopics.map(({ name }) => name) }
}
