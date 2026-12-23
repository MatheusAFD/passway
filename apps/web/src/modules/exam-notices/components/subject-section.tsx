import type { ExamNoticeSubjectResponse } from '@repo/api-types'
import { ChevronRight } from '@repo/ui/components/icons'
import { useId } from 'react'
import { formatExamShare } from '../utils/format'

interface SubjectSectionProps {
  subject: ExamNoticeSubjectResponse
}

export function SubjectSection({ subject }: SubjectSectionProps) {
  const headingId = useId()

  return (
    <section aria-labelledby={headingId}>
      <details className="group">
        <summary className="flex min-h-14 list-none items-center gap-3 px-4 py-3 -outline-offset-2 hover:bg-muted [&::-webkit-details-marker]:hidden">
          <ChevronRight
            aria-hidden="true"
            className="size-4 shrink-0 text-muted-foreground transition-transform group-open:rotate-90"
          />
          <span className="flex min-w-0 flex-1 flex-col gap-x-6 sm:flex-row sm:items-baseline sm:justify-between">
            <span id={headingId} className="font-medium">
              {subject.name}
            </span>
            <span className="text-sm text-muted-foreground tabular-nums">
              {`${formatExamShare(subject.examShare)} da prova · ${subject.questionCount} questões`}
            </span>
          </span>
        </summary>
        <ol className="list-decimal space-y-1.5 border-t bg-muted/50 py-4 pr-5 pl-16 text-sm">
          {subject.items.map((item) => (
            <li key={item.text}>{item.text}</li>
          ))}
        </ol>
      </details>
    </section>
  )
}
