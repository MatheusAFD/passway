import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { MockExamOptions } from '@/modules/mock-exam/components/mock-exam-options'
import { ApiError } from '@/services/error'
import { getMockExamOverviewOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/mock-exams/')({ component: MockExamsPage })

function MockExamsPage() {
  const { data: options, isPending, error } = useQuery(getMockExamOverviewOptions())

  if (isPending) return <PageLoading />
  if (error instanceof ApiError && error.status === HttpStatusCodes.CONFLICT) {
    return <ExamNoticeRequired />
  }
  if (error) return <PageError />

  return <MockExamOptions options={options} />
}
