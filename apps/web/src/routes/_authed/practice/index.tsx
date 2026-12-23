import { PageError } from '@/common/components/page-error'
import { PageHeader } from '@/common/components/page-header'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { SubjectProgress } from '@/modules/practice/components/subject-progress'
import { formatAccuracy } from '@/modules/practice/utils/format'
import { getPracticeProgressOptions } from '@repo/api-types/react-query'
import { buttonVariants } from '@repo/ui/components/button'
import { Card } from '@repo/ui/components/card'
import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/practice/')({ component: PracticePage })

function PracticePage() {
  const { data: progress, isPending, error } = useQuery(getPracticeProgressOptions())

  if (isPending) return <PageLoading />
  if (error?.status === HttpStatusCodes.CONFLICT) {
    return <ExamNoticeRequired />
  }
  if (error) return <PageError />

  const wrongCount = progress.answered - progress.correct

  return (
    <div className="space-y-6">
      <PageHeader title="Praticar" description={`No total: ${formatAccuracy(progress)}`}>
        {wrongCount > 0 && (
          <Link to="/practice/questions" search={{ mode: 'Wrong' }} className={buttonVariants()}>
            {`Refazer o que errei (${wrongCount})`}
          </Link>
        )}
      </PageHeader>
      <Card className="divide-y overflow-hidden">
        {progress.subjects.map((subject) => (
          <SubjectProgress key={subject.slug} subject={subject} />
        ))}
      </Card>
    </div>
  )
}
