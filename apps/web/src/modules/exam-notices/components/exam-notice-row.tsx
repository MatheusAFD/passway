import type { ExamNoticeSummaryResponse } from '@repo/api-types'
import { Badge } from '@repo/ui/components/badge'
import { ChevronRight } from '@repo/ui/components/icons'
import { Link } from '@tanstack/react-router'
import { formatExamDate } from '../utils/format'

interface ExamNoticeRowProps {
  examNotice: ExamNoticeSummaryResponse
  isStudied: boolean
}

export function ExamNoticeRow({ examNotice, isStudied }: ExamNoticeRowProps) {
  const { slug, name, board, year, subjectCount, examDate, isOwn } = examNotice

  return (
    <li>
      <Link
        to="/exam-notices/$slug"
        params={{ slug }}
        className="flex items-center gap-4 px-5 py-4 -outline-offset-2 hover:bg-muted"
      >
        <span className="flex min-w-0 flex-1 flex-col gap-x-6 gap-y-1 sm:flex-row sm:items-center">
          <span className="min-w-0 flex-1 space-y-0.5">
            <span className="flex flex-wrap items-center gap-x-2.5 gap-y-1 font-medium">
              {name}
              {isStudied && <Badge variant="primary">Estudando</Badge>}
              {isOwn && <Badge>Só seu</Badge>}
            </span>
            <span className="block text-sm text-muted-foreground">
              {`${board} · ${year} · ${subjectCount} matérias`}
            </span>
          </span>
          <span className="text-sm text-muted-foreground tabular-nums">
            {`Prova: ${formatExamDate(examDate)}`}
          </span>
        </span>
        <ChevronRight aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
      </Link>
    </li>
  )
}
