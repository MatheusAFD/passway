import { formatDuration } from '@/modules/study-plan/utils/format'
import type { MockExamResultResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'
import { formatStartDate } from '../utils/format'
import { ResultReview } from './result-review'
import { ResultSubjects } from './result-subjects'
import { ResultSummary } from './result-summary'

interface MockExamResultProps {
  result: MockExamResultResponse
}

export function MockExamResult({ result }: MockExamResultProps) {
  const title = result.kind === 'FullExam' ? result.name : 'Simulado curto'

  return (
    <div className="space-y-6">
      <header className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="space-y-1">
          <h1 className="text-2xl font-semibold">Resultado</h1>
          <p className="text-sm text-muted-foreground">
            {`${title} · ${formatStartDate(result.startedAt)} · ${formatDuration(result.minutesSpent)}`}
          </p>
        </div>
        <Link to="/mock-exams" className={buttonVariants({ variant: 'outline' })}>
          Ver simulados
        </Link>
      </header>

      <ResultSummary result={result} />
      <ResultSubjects subjects={result.subjects} />
      <ResultReview questions={result.questions} passages={result.passages} />
    </div>
  )
}
