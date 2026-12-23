import { PageHeader } from '@/common/components/page-header'
import { formatShortDate } from '@/common/utils/format'
import { formatDuration } from '@/modules/study-plan/utils/format'
import type { MockExamResultResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'
import { ResultReview } from './result-review'
import { ResultSubjects } from './result-subjects'
import { ResultSummary } from './result-summary'

interface MockExamResultProps {
  result: MockExamResultResponse
}

export function MockExamResult({ result }: MockExamResultProps) {
  const title = result.kind === 'FullExam' ? result.name : 'Simulado curto'

  return (
    <div className="mx-auto max-w-3xl space-y-6">
      <PageHeader
        title="Resultado"
        description={`${title} · ${formatShortDate(result.startedAt)} · ${formatDuration(result.minutesSpent)}`}
      >
        <Link to="/mock-exams" className={buttonVariants({ variant: 'outline' })}>
          Ver simulados
        </Link>
      </PageHeader>

      <ResultSummary result={result} />
      <ResultSubjects subjects={result.subjects} />
      <ResultReview questions={result.questions} passages={result.passages} />
    </div>
  )
}
