import type { KnownTopicResponse } from '@repo/api-types'

export interface KnownTopics {
  bySlug: Map<string, KnownTopicResponse>
  groups: [string, KnownTopicResponse[]][]
}

export function indexKnownTopics(topics: KnownTopicResponse[]): KnownTopics {
  const groups = new Map<string, KnownTopicResponse[]>()
  for (const topic of topics) {
    const group = groups.get(topic.subjectName)
    if (group) group.push(topic)
    else groups.set(topic.subjectName, [topic])
  }

  return {
    bySlug: new Map(topics.map((topic) => [topic.slug, topic])),
    groups: [...groups],
  }
}
