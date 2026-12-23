import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { RoutineRequired } from '@/modules/study-plan/components/routine-required'
import { StudyWeek } from '@/modules/study-plan/components/study-week'
import { ensureStudyWeekOptions, listStudyGoalsOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/study-plan/')({ component: StudyPlanPage })

function StudyPlanPage() {
  const studyGoals = useQuery(listStudyGoalsOptions())
  const {
    data: week,
    isPending,
    error,
  } = useQuery({ ...ensureStudyWeekOptions(), enabled: !!studyGoals.data?.length })

  if (studyGoals.isPending) return <PageLoading />
  if (studyGoals.isError) return <PageError />
  if (studyGoals.data.length === 0) return <ExamNoticeRequired />

  if (isPending) return <PageLoading />
  if (error?.status === HttpStatusCodes.CONFLICT) {
    return <RoutineRequired />
  }
  if (error) return <PageError />

  return <StudyWeek week={week} />
}
