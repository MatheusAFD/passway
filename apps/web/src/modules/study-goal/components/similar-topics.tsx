import type { SimilarTopicResponse } from '@repo/api-types'
import { listStudyGoalsOptions } from '@repo/api-types/react-query'
import { cn } from '@repo/ui/lib/utils'
import { useQuery } from '@tanstack/react-query'
import { formatSimilarTopic } from '../utils/format'

interface SimilarTopicsProps {
  similarTopics: SimilarTopicResponse[]
  className?: string
}

export function SimilarTopics({ similarTopics, className }: SimilarTopicsProps) {
  const { data: studyGoals = [] } = useQuery(listStudyGoalsOptions())

  return similarTopics.map((similar) => {
    const text = formatSimilarTopic(similar, studyGoals)

    return (
      text && (
        <p key={text} className={cn('text-xs text-muted-foreground', className)}>
          {text}
        </p>
      )
    )
  })
}
