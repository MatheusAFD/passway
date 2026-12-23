import { listStudyGoalsOptions } from '@repo/api-types/react-query'
import { cn } from '@repo/ui/lib/utils'
import { useQuery } from '@tanstack/react-query'
import { formatServedNotices } from '../utils/format'

interface ServedNoticesProps {
  slugs: string[]
  className?: string
}

export function ServedNotices({ slugs, className }: ServedNoticesProps) {
  const { data: studyGoals = [] } = useQuery(listStudyGoalsOptions())
  const text = formatServedNotices(slugs, studyGoals)

  if (!text) return null

  return <p className={cn('text-xs text-muted-foreground', className)}>{text}</p>
}
