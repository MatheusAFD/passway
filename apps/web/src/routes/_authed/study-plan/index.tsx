import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { RoutineRequired } from '@/modules/study-plan/components/routine-required'
import { StudyWeek } from '@/modules/study-plan/components/study-week'
import { ApiError } from '@/services/error'
import { useStudyWeek } from '@/services/http/study-plan/use-study-plan-service'
import { getStudyGoalOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/study-plan/')({ component: StudyPlanPage })

function StudyPlanPage() {
  const studyGoal = useQuery(getStudyGoalOptions())
  const { data: week, isPending, error } = useStudyWeek({ enabled: !!studyGoal.data })

  if (studyGoal.isPending) return <PageLoading />
  if (studyGoal.isError) return <PageError />
  if (!studyGoal.data) return <ExamNoticeRequired />

  if (isPending) return <PageLoading />
  if (error instanceof ApiError && error.status === HttpStatusCodes.CONFLICT) {
    return <RoutineRequired />
  }
  if (error) return <PageError />

  return <StudyWeek week={week} />
}
