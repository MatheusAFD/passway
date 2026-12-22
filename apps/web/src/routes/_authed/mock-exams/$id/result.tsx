import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { MockExamNotFound } from '@/modules/mock-exam/components/mock-exam-not-found'
import { MockExamResult } from '@/modules/mock-exam/components/mock-exam-result'
import { ApiError } from '@/services/error'
import { getMockExamResultOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { Navigate, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/mock-exams/$id/result')({
  component: MockExamResultPage,
})

function MockExamResultPage() {
  const { id } = Route.useParams()
  const { data: result, isPending, error } = useQuery(getMockExamResultOptions({ path: { id } }))

  if (isPending) return <PageLoading />
  if (error instanceof ApiError && error.status === HttpStatusCodes.CONFLICT) {
    return <Navigate to="/mock-exams/$id" params={{ id }} replace />
  }
  if (error instanceof ApiError && error.status === HttpStatusCodes.NOT_FOUND) {
    return <MockExamNotFound />
  }
  if (error) return <PageError />

  return <MockExamResult result={result} />
}
