import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { ExamNoticeCard } from '@/modules/exam-notices/components/exam-notice-card'
import { listExamNoticesOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/exam-notices/')({ component: ExamNoticesPage })

function ExamNoticesPage() {
  const { data: examNotices, isPending, isError } = useQuery(listExamNoticesOptions())

  if (isPending) return <PageLoading />
  if (isError) return <PageError />

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-semibold">Editais</h1>
      {examNotices.length === 0 && (
        <p className="text-muted-foreground">Ainda não há editais por aqui.</p>
      )}
      <div className="grid gap-4 sm:grid-cols-2">
        {examNotices.map((examNotice) => (
          <ExamNoticeCard key={examNotice.slug} examNotice={examNotice} />
        ))}
      </div>
    </div>
  )
}
