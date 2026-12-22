import type { ExamNoticeSubjectResponse } from '@repo/api-types'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import { useId } from 'react'
import { formatExamShare } from '../utils/format'

interface SubjectSectionProps {
  subject: ExamNoticeSubjectResponse
}

export function SubjectSection({ subject }: SubjectSectionProps) {
  const headingId = useId()

  return (
    <section aria-labelledby={headingId}>
      <Card>
        <CardHeader className="sm:flex-row sm:items-baseline sm:justify-between">
          <h2 id={headingId} className="font-semibold">
            {subject.name}
          </h2>
          <p className="text-sm text-muted-foreground">
            {`${formatExamShare(subject.examShare)} da prova · ${subject.questionCount} questões`}
          </p>
        </CardHeader>
        <CardContent>
          <ol className="list-decimal space-y-1 pl-5 text-sm">
            {subject.items.map((item) => (
              <li key={item.text}>{item.text}</li>
            ))}
          </ol>
        </CardContent>
      </Card>
    </section>
  )
}
