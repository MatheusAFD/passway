import type { NoticeReviewTopicResponse } from '@repo/api-types'
import type { KnownTopics } from '../utils/known-topics'
import type { ResolvedTopic } from '../utils/review'

interface MatchDetailProps {
  topic: ResolvedTopic
  suggestion: NoticeReviewTopicResponse | null
  knownTopics: KnownTopics
}

export function MatchDetail({ topic, suggestion, knownTopics }: MatchDetailProps) {
  if (topic.status !== 'same' && topic.status !== 'similar') return null

  const known = knownTopics.bySlug.get(topic.slug ?? '')

  return (
    <div className="space-y-1 rounded-xl bg-muted px-4 py-3 text-sm">
      <p>
        {topic.status === 'same' ? 'Igual a ' : 'Parecido com '}
        <span className="font-medium">{known?.name ?? topic.slug}</span>
        <span className="text-muted-foreground">{known && ` · ${known.subjectName}`}</span>
      </p>
      {topic.status === 'similar' && suggestion?.difference && (
        <p>{`O que muda: ${suggestion.difference}`}</p>
      )}
      {topic.status === 'same' && known?.text && (
        <p className="text-muted-foreground">
          {known.examNoticeName && `Em ${known.examNoticeName}: `}
          {known.text}
        </p>
      )}
    </div>
  )
}
