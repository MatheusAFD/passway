import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { SubjectProgress } from '@/modules/practice/components/subject-progress'
import { formatAccuracy } from '@/modules/practice/utils/format'
import { ApiError } from '@/services/error'
import { getPracticeProgressOptions } from '@repo/api-types/react-query'
import { buttonVariants } from '@repo/ui/components/button'
import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/practice/')({ component: PracticePage })

function PracticePage() {
  const { data: progress, isPending, error } = useQuery(getPracticeProgressOptions())

  if (isPending) return <PageLoading />
  if (error instanceof ApiError && error.status === HttpStatusCodes.CONFLICT) {
    return <ExamNoticeRequired />
  }
  if (error) return <PageError />

  const wrongCount = progress.answered - progress.correct

  return (
    <div className="space-y-6">
      <header className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="space-y-1">
          <h1 className="text-2xl font-semibold">Praticar</h1>
          <p className="text-sm text-muted-foreground">{progress.examNoticeName}</p>
          <p className="text-sm">No total: {formatAccuracy(progress)}</p>
        </div>
        {wrongCount > 0 && (
          <Link to="/practice/questions" search={{ mode: 'Wrong' }} className={buttonVariants()}>
            {`Refazer o que errei (${wrongCount})`}
          </Link>
        )}
      </header>

      {progress.subjects.map((subject) => (
        <SubjectProgress key={subject.slug} subject={subject} />
      ))}
    </div>
  )
}
