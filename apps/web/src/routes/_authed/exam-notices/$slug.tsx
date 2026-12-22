import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ExamNoticeDetail } from '@/modules/exam-notices/components/exam-notice-detail'
import { ExamNoticeNotFound } from '@/modules/exam-notices/components/exam-notice-not-found'
import { ApiError } from '@/services/error'
import { getExamNoticeOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/exam-notices/$slug')({ component: ExamNoticePage })

function ExamNoticePage() {
  const { slug } = Route.useParams()
  const { data: examNotice, isPending, error } = useQuery(getExamNoticeOptions({ path: { slug } }))

  if (isPending) return <PageLoading />
  if (error instanceof ApiError && error.status === HttpStatusCodes.NOT_FOUND) {
    return <ExamNoticeNotFound />
  }
  if (error) return <PageError />

  return <ExamNoticeDetail examNotice={examNotice} />
}
