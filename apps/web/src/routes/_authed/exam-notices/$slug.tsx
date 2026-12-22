import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ExamNoticeDetail } from '@/modules/exam-notices/components/exam-notice-detail'
import { ApiError } from '@/services/error'
import { useExamNotice } from '@/services/http/exam-notices/use-exam-notices-service'
import { buttonVariants } from '@repo/ui/components/button'
import { Link, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/exam-notices/$slug')({ component: ExamNoticePage })

function ExamNoticePage() {
  const { slug } = Route.useParams()
  const { data: examNotice, isPending, error } = useExamNotice(slug)

  if (isPending) return <PageLoading />
  if (error instanceof ApiError && error.status === HttpStatusCodes.NOT_FOUND) {
    return (
      <div className="flex flex-col items-center gap-4 py-24 text-center">
        <h1 className="text-xl font-semibold">Não achamos este edital</h1>
        <Link to="/exam-notices" className={buttonVariants()}>
          Ver editais
        </Link>
      </div>
    )
  }
  if (error) return <PageError />

  return <ExamNoticeDetail examNotice={examNotice} />
}
