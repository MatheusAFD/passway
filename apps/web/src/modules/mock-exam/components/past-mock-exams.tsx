import { formatQuestionCount, formatScoreShare, formatShortDate } from '@/common/utils/format'
import type { PastMockExamResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import { Link } from '@tanstack/react-router'
import { formatPoints } from '../utils/format'

interface PastMockExamsProps {
  mockExams: PastMockExamResponse[]
}

export function PastMockExams({ mockExams }: PastMockExamsProps) {
  return (
    <Card>
      <CardHeader>
        <h2 className="font-semibold">Anteriores</h2>
      </CardHeader>
      <CardContent className="pb-1">
        <ul className="divide-y">
          {mockExams.map(({ id, name, kind, startedAt, questionCount, points, maxPoints }) => {
            const title =
              kind === 'FullExam' ? name : `Curto, ${formatQuestionCount(questionCount)}`
            return (
              <li key={id} className="flex flex-wrap items-center justify-between gap-3 py-4">
                <div className="space-y-1">
                  <p className="font-medium">{title}</p>
                  <p className="text-sm text-muted-foreground">
                    {`${formatShortDate(startedAt)} · ${formatPoints(points)} (${formatScoreShare(points, maxPoints)})`}
                  </p>
                </div>
                <Link
                  to="/mock-exams/$id/result"
                  params={{ id }}
                  aria-label={`Ver resultado: ${title}`}
                  className={buttonVariants({ variant: 'outline', size: 'sm' })}
                >
                  Ver
                </Link>
              </li>
            )
          })}
        </ul>
      </CardContent>
    </Card>
  )
}
