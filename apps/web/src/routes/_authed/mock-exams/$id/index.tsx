import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { MockExamNotFound } from '@/modules/mock-exam/components/mock-exam-not-found'
import { MockExamSheet } from '@/modules/mock-exam/components/mock-exam-sheet'
import { ApiError } from '@/services/error'
import { getMockExamOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { Navigate, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/mock-exams/$id/')({ component: MockExamPage })

function MockExamPage() {
  const { id } = Route.useParams()
  const {
    data: mockExam,
    dataUpdatedAt,
    isPending,
    error,
  } = useQuery(getMockExamOptions({ path: { id } }))

  if (isPending) return <PageLoading />
  if (error instanceof ApiError && error.status === HttpStatusCodes.CONFLICT) {
    return <Navigate to="/mock-exams/$id/result" params={{ id }} replace />
  }
  if (error instanceof ApiError && error.status === HttpStatusCodes.NOT_FOUND) {
    return <MockExamNotFound />
  }
  // A failed background refetch must not take the exam off the screen.
  if (!mockExam) return <PageError />

  return <MockExamSheet key={id} mockExam={mockExam} receivedAt={dataUpdatedAt} />
}
