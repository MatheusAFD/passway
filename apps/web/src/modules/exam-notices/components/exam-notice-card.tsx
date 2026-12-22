import type { ExamNoticeSummaryResponse } from '@repo/api-types'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@repo/ui/components/card'
import { Link } from '@tanstack/react-router'
import { formatExamDate } from '../utils/format'

interface ExamNoticeCardProps {
  examNotice: ExamNoticeSummaryResponse
}

export function ExamNoticeCard({ examNotice }: ExamNoticeCardProps) {
  return (
    <Link
      to="/exam-notices/$slug"
      params={{ slug: examNotice.slug }}
      className="rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
    >
      <Card className="h-full transition-colors hover:border-foreground/30">
        <CardHeader>
          <CardTitle className="leading-snug">{examNotice.name}</CardTitle>
          <CardDescription>
            {examNotice.board} · {examNotice.year} · {examNotice.subjectCount} matérias
          </CardDescription>
        </CardHeader>
        <CardContent className="text-sm">Prova: {formatExamDate(examNotice.examDate)}</CardContent>
      </Card>
    </Link>
  )
}
