import type { ExamNoticeSubjectResponse } from '@repo/api-types'
import { Badge } from '@repo/ui/components/badge'
import { DisclosureButton, DisclosureContent } from '@repo/ui/components/disclosure'
import { useId, useState } from 'react'
import { formatExamShare } from '../utils/format'

interface SubjectSectionProps {
  subject: ExamNoticeSubjectResponse
}

export function SubjectSection({ subject }: SubjectSectionProps) {
  const headingId = useId()
  const itemsId = useId()
  const [isOpen, setIsOpen] = useState(false)

  return (
    <section aria-labelledby={headingId}>
      <DisclosureButton
        isOpen={isOpen}
        aria-controls={itemsId}
        onClick={() => setIsOpen(!isOpen)}
        className="min-h-14 w-full gap-3 rounded-none px-4 py-3 -outline-offset-2"
      >
        <span className="flex min-w-0 flex-1 flex-col gap-x-6 sm:flex-row sm:items-baseline sm:justify-between">
          <span id={headingId} className="font-medium">
            {subject.name}
          </span>
          <span className="text-sm text-muted-foreground tabular-nums">
            {`${formatExamShare(subject.examShare)} da prova · ${subject.questionCount} questões`}
            {subject.isQuestionCountEstimated && <Badge className="ml-2">estimado</Badge>}
          </span>
        </span>
      </DisclosureButton>
      <DisclosureContent id={itemsId} isOpen={isOpen}>
        <ol className="list-decimal space-y-1.5 border-t bg-muted/50 py-4 pr-5 pl-16 text-sm">
          {subject.items.map((item) => (
            <li key={item.text}>{item.text}</li>
          ))}
        </ol>
      </DisclosureContent>
    </section>
  )
}
