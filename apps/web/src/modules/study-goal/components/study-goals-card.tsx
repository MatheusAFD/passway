import { formatScoreShare } from '@/common/utils/format'
import { formatDaysLeft } from '@/modules/exam-notices/utils/format'
import type { StudyGoalResponse } from '@repo/api-types'
import { getStudyGoalsProgressOptions } from '@repo/api-types/react-query'
import { ArchGauge } from '@repo/ui/components/arch-gauge'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'

interface StudyGoalsCardProps {
  studyGoals: StudyGoalResponse[]
  today: string
}

export function StudyGoalsCard({ studyGoals, today }: StudyGoalsCardProps) {
  const { data: progress } = useQuery(getStudyGoalsProgressOptions())

  return (
    <section aria-labelledby="study-goals-heading">
      <Card>
        <CardHeader className="flex-row items-baseline justify-between pb-1">
          <h2 id="study-goals-heading" className="font-semibold">
            {studyGoals.length === 1 ? 'Sua prova' : 'Suas provas'}
          </h2>
          <Link
            to="/exam-notices"
            className="text-sm font-medium text-primary underline-offset-4 hover:underline"
          >
            Adicionar
          </Link>
        </CardHeader>
        <CardContent className="px-2 pb-2">
          <ul>
            {studyGoals.map(({ examNoticeSlug, examNoticeName, examDate }) => {
              const share =
                progress?.find((goal) => goal.examNoticeSlug === examNoticeSlug)?.studiedShare ?? 0
              return (
                <li key={examNoticeSlug}>
                  <Link
                    to="/exam-notices/$slug"
                    params={{ slug: examNoticeSlug }}
                    className="flex items-center gap-4 rounded-xl p-3 transition-colors hover:bg-muted"
                  >
                    <ArchGauge share={share} className="h-13 w-10.5" />
                    <span className="min-w-0 space-y-1">
                      <span className="block text-sm leading-snug font-medium">
                        {examNoticeName}
                      </span>
                      <span className="flex flex-wrap gap-x-3 text-xs text-muted-foreground tabular-nums">
                        <span>{formatDaysLeft(examDate, today)}</span>
                        <span>{`${formatScoreShare(share, 1)} estudado`}</span>
                      </span>
                    </span>
                  </Link>
                </li>
              )
            })}
          </ul>
        </CardContent>
      </Card>
    </section>
  )
}
